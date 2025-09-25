package com.ssafy.jeolyakmon.report.service;

import com.ssafy.jeolyakmon.budget.dto.response.BudgetResponse;
import com.ssafy.jeolyakmon.budget.service.BudgetService;
import com.ssafy.jeolyakmon.card.dto.Response.ResponseMonthReport;
import com.ssafy.jeolyakmon.card.dto.Response.ResponseWeekReport;
import com.ssafy.jeolyakmon.card.repository.BudgetRepository;
import com.ssafy.jeolyakmon.card.repository.TransactionsRawRepository;
import com.ssafy.jeolyakmon.card.service.MonthReportService;
import com.ssafy.jeolyakmon.card.service.WeekReportService;
import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.entity.Budget;
import com.ssafy.jeolyakmon.entity.Category;
import com.ssafy.jeolyakmon.entity.DailyAdvice;
import com.ssafy.jeolyakmon.entity.DailySpend;
import com.ssafy.jeolyakmon.entity.MonthlyCategorySummary;
import com.ssafy.jeolyakmon.entity.MonthlySummary;
import com.ssafy.jeolyakmon.entity.TransactionsRaw;
import com.ssafy.jeolyakmon.entity.User;
import com.ssafy.jeolyakmon.entity.WeeklyCategorySummary;
import com.ssafy.jeolyakmon.entity.WeeklySummary;
import com.ssafy.jeolyakmon.report.dto.DailyInsightResponse;
import com.ssafy.jeolyakmon.report.dto.MonthlyCategoryBreakdownDto;
import com.ssafy.jeolyakmon.report.dto.MonthlyReportDto;
import com.ssafy.jeolyakmon.report.dto.TotalSavingResponse;
import com.ssafy.jeolyakmon.report.dto.WeeklyBriefResponse;
import com.ssafy.jeolyakmon.report.dto.WeeklyCategoryBreakdownDto;
import com.ssafy.jeolyakmon.report.dto.WeeklyReportDto;
import com.ssafy.jeolyakmon.report.exception.DuplicateDailyAdviceException;
import com.ssafy.jeolyakmon.report.repository.CategoryRepository;
import com.ssafy.jeolyakmon.report.repository.DailyAdviceRepository;
import com.ssafy.jeolyakmon.report.repository.DailySpendRepository;
import com.ssafy.jeolyakmon.report.repository.MonthlyCategorySummaryRepository;
import com.ssafy.jeolyakmon.report.repository.MonthlySummaryRepository;
import com.ssafy.jeolyakmon.report.repository.WeeklyCategorySummaryRepository;
import com.ssafy.jeolyakmon.report.repository.WeeklySummaryRepository;
import java.math.BigDecimal;
import java.math.RoundingMode;
import java.time.LocalDate;
import java.time.YearMonth;
import java.time.temporal.ChronoField;
import java.util.ArrayList;
import java.util.Collections;
import java.util.Comparator;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.NoSuchElementException;
import java.util.Optional;
import java.util.stream.Collectors;
import lombok.RequiredArgsConstructor;
import lombok.extern.slf4j.Slf4j;
import org.apache.commons.codec.digest.DigestUtils;
import org.springframework.data.domain.Sort;
import org.springframework.http.HttpStatusCode;
import org.springframework.http.MediaType;
import org.springframework.security.core.userdetails.UsernameNotFoundException;
import org.springframework.stereotype.Service;
import static java.time.DayOfWeek.MONDAY;
import static java.time.temporal.TemporalAdjusters.previousOrSame;

import org.springframework.transaction.annotation.Transactional;
import org.springframework.web.reactive.function.client.WebClient;
import reactor.core.publisher.Mono;

@Service
@RequiredArgsConstructor
@Slf4j
public class ReportServiceImpl implements ReportService {


    private final BudgetService budgetService;
    private final BudgetRepository budgetRepository;
    private final WebClient aiWebClient;
    private final DailyAdviceRepository dailyAdviceRepository;
    private final UserRepository userRepository;
    private final WeeklySummaryRepository weeklySummaryRepository;
    private final WeeklyCategorySummaryRepository weeklyCategorySummaryRepository;
    private final CategoryRepository categoryRepository;
    private final TransactionsRawRepository transactionsRawRepository;
    private final WeekReportService weekReportService;
    private final MonthReportService monthReportService;
    private final MonthlySummaryRepository monthlySummaryRepository;
    private final MonthlyCategorySummaryRepository monthlyCategorySummaryRepository;
    private final DailySpendRepository dailySpendRepository;

    private String calculateHash(BudgetResponse req, String publicId) {
        String raw = publicId + "_" + req.getMeta().getDate();
        return DigestUtils.sha256Hex(raw); // Apache Commons Codec
    }
    private static BigDecimal nvl(BigDecimal v) {
        return (v == null) ? BigDecimal.ZERO : v;
    }

    private static List<LocalDate> mondaysOf(YearMonth ym) {
        LocalDate first = ym.atDay(1);
        LocalDate last  = ym.atEndOfMonth();

        LocalDate cur = first.with(previousOrSame(MONDAY));
        if (cur.isBefore(first)) cur = cur.plusWeeks(1); // 이전달 월요일이면 다음 주부터 시작

        List<LocalDate> weeks = new ArrayList<>();
        while (!cur.isAfter(last)) {
            weeks.add(cur);
            cur = cur.plusWeeks(1);
        }
        return weeks;
    }

    @Override
    @Transactional
    public BudgetResponse generateDailyReports(String publicId) {

        User user = userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new UsernameNotFoundException(publicId));

        BudgetResponse req = budgetService.getDailyReport(publicId);

        int budget = Optional.ofNullable(req.getBudget().getYDailyBudget()).orElse(0);
        int spend  = Optional.ofNullable(req.getBudget().getYDailySpend()).orElse(0);
        int totalSaving = budget - spend;

        user.setTotalSaving(user.getTotalSaving() + totalSaving);


// 지급 금액 계산

        if (totalSaving < 0) totalSaving = 0;
        long amount = 1000L + totalSaving;

// DailySpend 저장 (upsert)

        LocalDate today = req.getMeta().getDate(); // KST 기준에서 만들어진 값이라면 이것을 신뢰
        DailySpend dailySpend = dailySpendRepository
                .findByUser_IdAndDate(user.getId(), today)
                .orElseGet(() -> DailySpend.builder()
                        .user(user)
                        .date(today)
                        .received(false)
                        .build());

        // 이미 수령했다면 금액을 덮어쓰지 않음
        if (!dailySpend.isReceived()) {
            dailySpend.setAmount(amount);
        }

        dailySpendRepository.save(dailySpend);


        // 4) AI 호출
        DailyInsightResponse res = aiWebClient.post()
                .uri("/api/AI/insights/daily-tips")
                .contentType(MediaType.APPLICATION_JSON)
                .bodyValue(req)
                .retrieve()
                .bodyToMono(DailyInsightResponse.class)
                .onErrorResume(ex -> {
                    // 실패 시 기본 메시지 반환
                    DailyInsightResponse fallback = DailyInsightResponse.builder()
                            .tips(List.of(
                                    "오늘은 지출 데이터가 적거나 분석 서버와 통신에 문제가 있었습니다.",
                                    "상위 지출 카테고리를 우선 점검하고 소액 결제를 줄여 보세요."
                            ))
                            .build();
                    return Mono.just(fallback);
                })
                .block();

        // 6) TODO: 결과 저장/전송/로그
        List<String> tips = (res == null || res.getTips() == null) ? List.of() : res.getTips();
        log.info("[AI] Daily insight ({}개) = {}", tips.size(), String.join(" / ", tips));

        String hash = calculateHash(req, publicId);

        boolean exists = dailyAdviceRepository.existsByInputsHash(hash);
        if (exists) {
            String msg = "DailyAdvice already exists for user=" + publicId + ", date=" + req.getMeta().getDate();
            log.warn(msg);
            throw new DuplicateDailyAdviceException(msg);
        }


        List<DailyAdvice> entities = tips.stream()
                .limit(5) // ⬅️ 반드시 5개로 제한한다면 유지, 아니면 제거
                .map(tip -> DailyAdvice.builder()
                        .reportDate(req.getMeta().getDate())
                        .inputsHash(hash)
                        .text(tip)
                        .user(user)
                        .build())
                .toList();

        if (!entities.isEmpty()) {
            dailyAdviceRepository.saveAll(entities);
            log.info("DailyAdvice saved {} rows for user={} date={}", entities.size(), publicId, req.getMeta().getDate());
        } else {
            log.info("No tips to save for user={} date={}", publicId, req.getMeta().getDate());
        }

        return req;
    }


    public WeeklyReportDto getWeeklyReport(String publicId, LocalDate today) {
        if (today == null) {
            throw new IllegalArgumentException("weekStart is required (Monday of the week).");
        }
        LocalDate weekStart = today.with(previousOrSame(MONDAY));

        User user = userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new UsernameNotFoundException(publicId));
        Long userId = user.getId();

        LocalDate budgetKey = weekStart.withDayOfMonth(1)
                .with(java.time.temporal.TemporalAdjusters.firstInMonth(java.time.DayOfWeek.MONDAY));

        Budget budget = budgetRepository.findByUserIdAndMonth(userId, budgetKey);

        WeeklySummary current = weeklySummaryRepository
                .findByUser_IdAndWeekStart(userId, weekStart)
                .orElseThrow(() -> new NoSuchElementException("Weekly report not found. Generate it first."));

        List<WeeklyCategorySummary> currentCats = weeklyCategorySummaryRepository.findByWeeklySummary(current);

        LocalDate prevWeekStart = weekStart.minusWeeks(1);

        WeeklySummary previous = weeklySummaryRepository
                .findByUser_IdAndWeekStart(userId, prevWeekStart)
                .orElse(null);

        List<WeeklyCategorySummary> previousCats =
                (previous == null) ? List.of() : weeklyCategorySummaryRepository.findByWeeklySummary(previous);

        // 🔹 (중요) 모든 카테고리 선로딩 (13개 고정)
        List<Category> allCategories = categoryRepository.findAll(Sort.by("id")); // 정렬까지
        Map<Long, String> catNameMap = allCategories.stream()
                .collect(Collectors.toMap(Category::getId, Category::getCategory));

        // 금액 맵
        Map<Long, BigDecimal> nowMap = currentCats.stream()
                .collect(Collectors.toMap(
                        c -> c.getCategory().getId(),
                        WeeklyCategorySummary::getAmount,
                        BigDecimal::add
                ));
        Map<Long, BigDecimal> prevMap = previousCats.stream()
                .collect(Collectors.toMap(
                        c -> c.getCategory().getId(),
                        WeeklyCategorySummary::getAmount,
                        BigDecimal::add
                ));

        // 🔹 전체 카테고리 ID 기준으로 합치기 (없는 카테고리는 0으로 채움)
        List<WeeklyCategoryBreakdownDto> categories = allCategories.stream()
                .map(cat -> {
                    Long id = cat.getId();
                    BigDecimal now  = nvl(nowMap.get(id));
                    BigDecimal prev = nvl(prevMap.get(id));
                    BigDecimal diff = now.subtract(prev);
                    Double rate = (prev.signum() == 0) ? null
                            : diff.divide(prev, 4, RoundingMode.HALF_UP).doubleValue();

                    return WeeklyCategoryBreakdownDto.builder()
                            .categoryId(id)
                            .categoryName(cat.getCategory())
                            .amount(now)
                            .prevAmount(prev)
                            .diff(diff)
                            .rate(rate)
                            .build();
                })
                // 정렬: 이번 주 사용액 desc (원하면 고정 ID 순으로 바꿔도 됨)
                .sorted(Comparator.comparing(WeeklyCategoryBreakdownDto::getAmount).reversed())
                .collect(Collectors.toList());

        // 헤더
        BigDecimal total = nvl(current.getTotal());
        BigDecimal previousTotal = (previous == null) ? BigDecimal.ZERO : nvl(previous.getTotal());
        BigDecimal difference = total.subtract(previousTotal);
        Double totalRate = (previousTotal.signum() == 0) ? null
                : difference.divide(previousTotal, 4, RoundingMode.HALF_UP).doubleValue();

        LocalDate weekEnd = weekStart.plusDays(6);
        int weekOfMonth = weekStart.get(ChronoField.ALIGNED_WEEK_OF_MONTH);

        return WeeklyReportDto.builder()
                .weeklyBudget(budget.getWeeklyBudget())
                .weekStart(weekStart)
                .weekEnd(weekEnd)
                .weekOfMonth(weekOfMonth)
                .total(total)
                .previousTotal(previousTotal)
                .difference(difference)
                .rate(totalRate)
                .ment(current.getMent())
                .categories(categories)
                .build();
    }
    @Override
    @Transactional
    public void generateWeeklyReport(String publicId, LocalDate day) {
        // 1) 파라미터 정규화
        if (day == null) {
            day = LocalDate.now(java.time.ZoneId.of("Asia/Seoul"));
        }
        LocalDate thisWeekStart = day.with(previousOrSame(MONDAY));
        LocalDate weekStart = thisWeekStart.minusWeeks(1);
        LocalDate weekEnd   = weekStart.plusDays(6);

        // 2) 사용자 조회
        User user = userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new UsernameNotFoundException(publicId));
        Long userId = user.getId();

        // 3) 그 주의 지출 트랜잭션 로드 (transaction_type = '1')
        List<TransactionsRaw> txs = transactionsRawRepository.findByUserIdAndSpendDateBetween(userId, weekStart, weekEnd);

        // 4) 카테고리 사전 로드 (이름 → 엔티티)
        List<Category> categories = categoryRepository.findAll(Sort.by("id"));
        Map<String, Category> catByName = categories.stream()
                .collect(Collectors.toMap(Category::getCategory, c -> c));

        // 5) 합계/카테고리별 합계 집계
        BigDecimal total = BigDecimal.ZERO;
        Map<Category, BigDecimal> byCat = new java.util.HashMap<>();
        log.info("txs.size = {}", txs.size());
        for (TransactionsRaw t : txs) {
            Category cat = catByName.get(t.getCatType()); // 예: "식비", "교통" ...
            if (cat == null) continue; // 정의 밖 카테고리는 스킵

            BigDecimal amt = BigDecimal.valueOf(t.getAmount() == null ? 0L : t.getAmount());
            total = total.add(amt);
            byCat.merge(cat, amt, BigDecimal::add);
        }

        // 4) AI 서버 호출 (주간 요약 멘트 생성)
        String ment = null;
        ResponseWeekReport report = weekReportService.bringWeekReport(publicId);
        try {
            WeeklyBriefResponse res = aiWebClient.post()
                    .uri("https://j13c106.p.ssafy.io/api/AI/insights/weekly-brief")
                    .contentType(MediaType.APPLICATION_JSON)
                    .bodyValue(report) // 여기가 진짜로 무엇을 직렬화했는지 확인 필요
                    .retrieve()
                    .onStatus(HttpStatusCode::isError, cr ->
                            cr.bodyToMono(String.class).flatMap(body -> {
                                log.error("[weekly-brief] {} {}", cr.statusCode(), body); // ← FastAPI가 왜 422인지 상세 사유 나옴
                                return Mono.error(new RuntimeException("weekly-brief error: " + body));
                            })
                    )
                    .bodyToMono(WeeklyBriefResponse.class)
                    .block();
            ment = (res != null && res.getSummary() != null) ? res.getSummary() : "이번 주 지출 요약을 불러오는 데 실패했습니다.";
        } catch (Exception e) {
            log.error("AI 서버 호출 실패", e);
            ment = "이번 주 지출 요약을 불러오는 데 실패했습니다.";
        }

        // 8) weekly_summary 새로 생성 (builder 사용)
        WeeklySummary ws = WeeklySummary.builder()
                .user(user)
                .weekStart(weekStart)
                .total(total)
                .ment(ment)
                // createdAt 이 @CreationTimestamp 면 생략
                .build();
        weeklySummaryRepository.save(ws);


        if (!byCat.isEmpty()) {
            List<WeeklyCategorySummary> rows = byCat.entrySet().stream()
                    .map(e -> WeeklyCategorySummary.builder()
                            .weeklySummary(ws)
                            .category(e.getKey())
                            .amount(e.getValue())
                            .build())
                    .toList();
            weeklyCategorySummaryRepository.saveAll(rows);
        }
    }

    @Transactional
    public void generateMonthlyReport(String publicId, LocalDate anyDate) {
        // 1) 타겟 월(주간 week_start가 이 월에 속하는 것만 합산)
        LocalDate monthStart = anyDate.minusMonths(1).withDayOfMonth(1);
        LocalDate monthEnd   = monthStart.plusMonths(1).minusDays(1);

        // 2) 사용자
        User user = userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new UsernameNotFoundException(publicId));
        Long userId = user.getId();

        // 3) 이 월에 "시작한" 주간 요약들
        List<WeeklySummary> weeks =
                weeklySummaryRepository.findByUser_IdAndWeekStartBetween(userId, monthStart, monthEnd);
        if (weeks.isEmpty()) {
            // 기존 월간 데이터가 있다면 정리하고 종료(선택)
            monthlySummaryRepository.findByUser_IdAndMonthStart(userId, monthStart).ifPresent(ms -> {
                monthlyCategorySummaryRepository.deleteByMonthlySummary(ms);
                monthlySummaryRepository.delete(ms);
            });
            return;
        }

        // 4) 카테고리 서머리 로드
        List<WeeklyCategorySummary> wcsList =
                weeklyCategorySummaryRepository.findAllByWeeklySummaryIn(weeks);

        // 5) 합계/카테고리 합계
        BigDecimal total = weeks.stream()
                .map(WeeklySummary::getTotal)
                .map(ReportServiceImpl::nvl)
                .reduce(BigDecimal.ZERO, BigDecimal::add);

        Map<Category, BigDecimal> byCat = new HashMap<>();
        for (WeeklyCategorySummary wcs : wcsList) {
            byCat.merge(wcs.getCategory(), nvl(wcs.getAmount()), BigDecimal::add);
        }

        // 6) 기존 월간 요약/카테고리 삭제 → 새로 생성(빌더만 사용)
        monthlySummaryRepository.findByUser_IdAndMonthStart(userId, monthStart).ifPresent(ms -> {
            monthlyCategorySummaryRepository.deleteByMonthlySummary(ms);
            monthlySummaryRepository.delete(ms);
        });

        String ment = null;
        ResponseMonthReport report = monthReportService.bringMonthReport(publicId);
        try {
            WeeklyBriefResponse res = aiWebClient.post()
                    .uri("https://j13c106.p.ssafy.io/api/AI/insights/monthly-brief")
                    .contentType(MediaType.APPLICATION_JSON)
                    .bodyValue(report) // 여기가 진짜로 무엇을 직렬화했는지 확인 필요
                    .retrieve()
                    .onStatus(HttpStatusCode::isError, cr ->
                            cr.bodyToMono(String.class).flatMap(body -> {
                                log.error("[monthly-brief] {} {}", cr.statusCode(), body); // ← FastAPI가 왜 422인지 상세 사유 나옴
                                return Mono.error(new RuntimeException("monthly-brief error: " + body));
                            })
                    )
                    .bodyToMono(WeeklyBriefResponse.class)
                    .block();
            ment = (res != null && res.getSummary() != null) ? res.getSummary() : "이번 주 지출 요약을 불러오는 데 실패했습니다.";
        } catch (Exception e) {
            log.error("AI 서버 호출 실패", e);
            ment = "이번 주 지출 요약을 불러오는 데 실패했습니다.";
        }

        MonthlySummary ms = MonthlySummary.builder()
                .user(user)
                .monthStart(monthStart)
                .total(total)
                .ment(ment)
                .build();
        monthlySummaryRepository.save(ms);

        if (!byCat.isEmpty()) {
            List<MonthlyCategorySummary> rows = byCat.entrySet().stream()
                    .map(e -> MonthlyCategorySummary.builder()
                            .monthlySummary(ms)
                            .category(e.getKey())
                            .amount(e.getValue())
                            .build())
                    .toList();
            monthlyCategorySummaryRepository.saveAll(rows);
        }
    }

    @Override
    public DailyInsightResponse getDailyTips(String publicId, LocalDate date) {
        User user = userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new UsernameNotFoundException(publicId));

        List<DailyAdvice> dailyAdvices = dailyAdviceRepository.findByUser_IdAndReportDate(user.getId(), date);

        if (dailyAdvices.isEmpty()) {
            throw new NoSuchElementException( "No daily advice found for user=" + publicId + ", date=" + date);
        }
        List<String> tips = dailyAdvices.stream()
                .map(DailyAdvice::getText)
                .collect(Collectors.toList());
        return DailyInsightResponse.builder()
                .tips(tips)
                .build();

    }



    @Override
    @Transactional(readOnly = true)
    public List<WeeklyReportDto> getWeeklyReportsOfMonth(String publicId, LocalDate month) {
        if (month == null) {
            throw new IllegalArgumentException("month (any date in target month) is required.");
        }

        YearMonth ym = YearMonth.from(month);
        List<LocalDate> weekStarts = mondaysOf(ym);

        List<WeeklyReportDto> result = new ArrayList<>();
        for (LocalDate ws : weekStarts) {
            try {

                WeeklyReportDto dto = getWeeklyReport(publicId, ws);
                result.add(dto);
            } catch (NoSuchElementException ignore) {

            }
        }


        result.sort(Comparator.comparing(WeeklyReportDto::getWeekStart));
        return result;
    }


    @Override
    public MonthlyReportDto getMonthlyReport(String publicId, LocalDate anyDateInMonth) {
        if (anyDateInMonth == null) throw new IllegalArgumentException("anyDateInMonth is required.");

        LocalDate budgetKey = anyDateInMonth.withDayOfMonth(1)
                .with(java.time.temporal.TemporalAdjusters.firstInMonth(java.time.DayOfWeek.MONDAY));

        LocalDate monthStart = anyDateInMonth.withDayOfMonth(1);
        LocalDate monthEnd   = monthStart.plusMonths(1).minusDays(1);

        User user = userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new UsernameNotFoundException(publicId));
        Long userId = user.getId();

        // (선택) 예산
        Budget budget = budgetRepository.findByUserIdAndMonth(userId, budgetKey);

        // 이번 달
        MonthlySummary current = monthlySummaryRepository
                .findByUser_IdAndMonthStart(userId, monthStart)
                .orElseThrow(() -> new NoSuchElementException("Monthly report not found. Generate it first."));
        List<MonthlyCategorySummary> currentCats = monthlyCategorySummaryRepository.findByMonthlySummary(current);

        // 전월
        LocalDate prevMonthStart = monthStart.minusMonths(1);
        MonthlySummary previous = monthlySummaryRepository
                .findByUser_IdAndMonthStart(userId, prevMonthStart)
                .orElse(null);
        List<MonthlyCategorySummary> previousCats =
                (previous == null) ? List.of() : monthlyCategorySummaryRepository.findByMonthlySummary(previous);

        // 카테고리 선로딩(빈 카테고리도 0으로 노출)
        List<Category> allCategories = categoryRepository.findAll(Sort.by("id"));

        Map<Long, BigDecimal> nowMap = currentCats.stream()
                .collect(Collectors.toMap(
                        c -> c.getCategory().getId(),
                        MonthlyCategorySummary::getAmount,
                        BigDecimal::add
                ));
        Map<Long, BigDecimal> prevMap = previousCats.stream()
                .collect(Collectors.toMap(
                        c -> c.getCategory().getId(),
                        MonthlyCategorySummary::getAmount,
                        BigDecimal::add
                ));

        List<MonthlyCategoryBreakdownDto> categories = allCategories.stream()
                .map(cat -> {
                    Long id = cat.getId();
                    BigDecimal now  = nvl(nowMap.get(id));
                    BigDecimal prev = nvl(prevMap.get(id));
                    BigDecimal diff = now.subtract(prev);
                    Double rate = (prev.signum() == 0) ? null
                            : diff.divide(prev, 4, RoundingMode.HALF_UP).doubleValue();

                    return MonthlyCategoryBreakdownDto.builder()
                            .categoryId(id)
                            .categoryName(cat.getCategory())
                            .amount(now)
                            .prevAmount(prev)
                            .diff(diff)
                            .rate(rate)
                            .build();
                })
                .sorted(Comparator.comparing(MonthlyCategoryBreakdownDto::getAmount).reversed())
                .collect(Collectors.toList());

        BigDecimal total = nvl(current.getTotal());
        BigDecimal previousTotal = (previous == null) ? BigDecimal.ZERO : nvl(previous.getTotal());
        BigDecimal difference = total.subtract(previousTotal);
        Double totalRate = (previousTotal.signum() == 0) ? null
                : difference.divide(previousTotal, 4, RoundingMode.HALF_UP).doubleValue();

        return MonthlyReportDto.builder()
                .monthStart(monthStart)
                .monthEnd(monthEnd)
                .monthOfYear(monthStart.getMonthValue())
                .monthlyBudget(budget == null ? null : budget.getMonthlyBudget())
                .total(total)
                .previousTotal(previousTotal)
                .difference(difference)
                .rate(totalRate)
                .ment(current.getMent())
                .categories(categories)
                .build();
    }

    @Override
    public List<MonthlyReportDto> getMonthlyReportsByYear(String publicId, int year) {
        User user = userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new UsernameNotFoundException(publicId));
        Long userId = user.getId();

        LocalDate start = LocalDate.of(year, 1, 1);
        LocalDate end   = LocalDate.of(year, 12, 31);

        // 1) 해당 연도의 월간 요약들 (없으면 빈 리스트 반환)
        List<MonthlySummary> summaries =
                monthlySummaryRepository.findByUser_IdAndMonthStartBetweenOrderByMonthStartAsc(userId, start, end);
        if (summaries.isEmpty()) return List.of();

        // 2) 카테고리 서머리
        List<MonthlyCategorySummary> allCats =
                monthlyCategorySummaryRepository.findAllByMonthlySummaryInWithCategory(summaries);


        Map<Long, MonthlySummary> byId = summaries.stream()
                .collect(Collectors.toMap(MonthlySummary::getId, s -> s));
        Map<LocalDate, MonthlySummary> byMonthStart = summaries.stream()
                .collect(Collectors.toMap(MonthlySummary::getMonthStart, s -> s));

        // 월ID → 카테고리서머리 리스트
        Map<Long, List<MonthlyCategorySummary>> catsByMonthlyId = allCats.stream()
                .collect(Collectors.groupingBy(mcs -> mcs.getMonthlySummary().getId()));

        // 월별(catId→금액) 빠른 조회용: monthStart → (catId → amount)
        Map<LocalDate, Map<Long, BigDecimal>> monthCatAmountMap = new HashMap<>();
        for (MonthlyCategorySummary mcs : allCats) {
            LocalDate mStart = byId.get(mcs.getMonthlySummary().getId()).getMonthStart();
            Map<Long, BigDecimal> catMap = monthCatAmountMap.computeIfAbsent(mStart, k -> new HashMap<>());
            Long catId = mcs.getCategory().getId();
            catMap.merge(catId, nvl(mcs.getAmount()), BigDecimal::add);
        }

        Map<LocalDate, BigDecimal> monthlyBudgetMap = new HashMap<>();
        try {
            List<LocalDate> months = summaries.stream().map(MonthlySummary::getMonthStart).toList();
            for (Budget b : budgetRepository.findAllByUserIdAndMonthIn(userId, months)) {
                monthlyBudgetMap.put(b.getMonth(), b.getMonthlyBudget());
            }
        } catch (Exception ignore) { /* 예산 미사용 시 생략 가능 */ }

        // 4) 전체 카테고리 선로딩 → 빈 카테고리도 0으로
        List<Category> allCategories = categoryRepository.findAll(Sort.by("id"));

        // 5) DTO 변환
        return summaries.stream().map(ms -> {
            LocalDate monthStart = ms.getMonthStart();
            LocalDate monthEnd   = monthStart.plusMonths(1).minusDays(1);

            // 이번달 맵
            Map<Long, BigDecimal> nowMap = monthCatAmountMap.getOrDefault(monthStart, Collections.emptyMap());

            // 전월 총액/전월 맵
            LocalDate prevMonthStart = monthStart.minusMonths(1);
            BigDecimal previousTotal = Optional.ofNullable(byMonthStart.get(prevMonthStart))
                    .map(MonthlySummary::getTotal)
                    .map(ReportServiceImpl::nvl)
                    .orElse(BigDecimal.ZERO);
            Map<Long, BigDecimal> prevMap = monthCatAmountMap.getOrDefault(prevMonthStart, Collections.emptyMap());

            List<MonthlyCategoryBreakdownDto> categories = allCategories.stream()
                    .map(cat -> {
                        Long catId = cat.getId();
                        BigDecimal now  = nvl(nowMap.get(catId));
                        BigDecimal prev = nvl(prevMap.get(catId));
                        BigDecimal diff = now.subtract(prev);
                        Double rate = (prev.signum() == 0) ? null
                                : diff.divide(prev, 4, RoundingMode.HALF_UP).doubleValue();

                        return MonthlyCategoryBreakdownDto.builder()
                                .categoryId(catId)
                                .categoryName(cat.getCategory())
                                .amount(now)
                                .prevAmount(prev)
                                .diff(diff)
                                .rate(rate)
                                .build();
                    })
                    .sorted(Comparator.comparing(MonthlyCategoryBreakdownDto::getAmount).reversed())
                    .toList();

            // 헤더(총액 비교)
            BigDecimal total = nvl(ms.getTotal());
            BigDecimal difference = total.subtract(previousTotal);
            Double totalRate = (previousTotal.signum() == 0) ? null
                    : difference.divide(previousTotal, 4, RoundingMode.HALF_UP).doubleValue();

            return MonthlyReportDto.builder()
                    .monthStart(monthStart)
                    .monthEnd(monthEnd)
                    .monthOfYear(monthStart.getMonthValue())
                    .monthlyBudget(monthlyBudgetMap.getOrDefault(monthStart, null)) // 없으면 null
                    .total(total)
                    .previousTotal(previousTotal)
                    .difference(difference)
                    .rate(totalRate)
                    .ment(ms.getMent())
                    .categories(categories)
                    .build();
        }).toList();
    }
    @Override
    public TotalSavingResponse getTotalSaving(String publicId) {
        User user = userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new UsernameNotFoundException(publicId));
        return TotalSavingResponse.builder()
                .totalSaving(user.getTotalSaving())
                .build();
    }




}
