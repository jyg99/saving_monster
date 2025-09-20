package com.ssafy.jeolyakmon.report.service;

import com.ssafy.jeolyakmon.budget.dto.response.BudgetResponse;
import com.ssafy.jeolyakmon.budget.service.BudgetService;
import com.ssafy.jeolyakmon.card.dto.Response.ResponseWeekReport;
import com.ssafy.jeolyakmon.card.repository.BudgetRepository;
import com.ssafy.jeolyakmon.card.repository.TransactionsRawRepository;
import com.ssafy.jeolyakmon.card.service.WeekReportService;
import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.entity.Budget;
import com.ssafy.jeolyakmon.entity.Category;
import com.ssafy.jeolyakmon.entity.DailyAdvice;
import com.ssafy.jeolyakmon.entity.TransactionsRaw;
import com.ssafy.jeolyakmon.entity.User;
import com.ssafy.jeolyakmon.entity.WeeklyCategorySummary;
import com.ssafy.jeolyakmon.entity.WeeklySummary;
import com.ssafy.jeolyakmon.report.dto.DailyInsightResponse;
import com.ssafy.jeolyakmon.report.dto.WeeklyBriefResponse;
import com.ssafy.jeolyakmon.report.dto.WeeklyCategoryBreakdownDto;
import com.ssafy.jeolyakmon.report.dto.WeeklyReportDto;
import com.ssafy.jeolyakmon.report.exception.DuplicateDailyAdviceException;
import com.ssafy.jeolyakmon.report.repository.CategoryRepository;
import com.ssafy.jeolyakmon.report.repository.DailyAdviceRepository;
import com.ssafy.jeolyakmon.report.repository.WeeklyCategorySummaryRepository;
import com.ssafy.jeolyakmon.report.repository.WeeklySummaryRepository;
import java.math.BigDecimal;
import java.math.RoundingMode;
import java.time.LocalDate;
import java.time.YearMonth;
import java.time.temporal.ChronoField;
import java.util.ArrayList;
import java.util.Comparator;
import java.util.List;
import java.util.Map;
import java.util.NoSuchElementException;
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
    public BudgetResponse generateDailyReports(String publicId) {

        BudgetResponse req = budgetService.getDailyReport(publicId);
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
        log.info("[AI] Daily insight = {}", String.join(" / ", res.getTips()));

        String hash = calculateHash(req, publicId);

        boolean exists = dailyAdviceRepository.existsByInputsHash(hash);
        if (exists) {
            String msg = "DailyAdvice already exists for user=" + publicId + ", date=" + req.getMeta().getDate();
            log.warn(msg);
            throw new DuplicateDailyAdviceException(msg);
        }

        User user = userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new UsernameNotFoundException(publicId));
        for (String tip : res.getTips()) {
            DailyAdvice advice = DailyAdvice.builder()
                    .reportDate(req.getMeta().getDate())
                    .inputsHash(hash)
                    .text(tip)
                    .user(user)
                    .build();
            dailyAdviceRepository.save(advice);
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

        Budget budget = budgetRepository.findByUserIdAndMonth(userId, today.withDayOfMonth(1));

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
        List<TransactionsRaw> txs = transactionsRawRepository.findByUserIdAndSpendDateBetweenAndTransactionType(userId, weekStart, weekEnd, "1");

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


}
