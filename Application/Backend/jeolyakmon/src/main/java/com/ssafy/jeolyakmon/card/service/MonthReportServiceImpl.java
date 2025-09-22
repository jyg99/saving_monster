package com.ssafy.jeolyakmon.card.service;

import com.ssafy.jeolyakmon.budget.dto.response.Meta;
import com.ssafy.jeolyakmon.card.dto.Response.*;
import com.ssafy.jeolyakmon.card.repository.BudgetRepository;
import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.config.WeekOfYearUtils;
import com.ssafy.jeolyakmon.entity.User;
import com.ssafy.jeolyakmon.entity.WeeklySummary;
import com.ssafy.jeolyakmon.report.repository.WeeklyCategorySummaryRepository;
import com.ssafy.jeolyakmon.report.repository.WeeklySummaryRepository;
import jakarta.persistence.EntityNotFoundException;
import lombok.RequiredArgsConstructor;
import org.springframework.stereotype.Service;
import com.ssafy.jeolyakmon.entity.WeeklyCategorySummary;

import java.math.BigDecimal;
import java.math.RoundingMode;
import java.time.LocalDate;
import java.time.YearMonth;
import java.time.ZoneId;
import java.util.*;

@Service
@RequiredArgsConstructor
public class MonthReportServiceImpl implements MonthReportService{

    private final CardService cardSerive;
    private final UserRepository userRepository;
    private final BudgetRepository budgetRepository;
    private final WeeklySummaryRepository weeklySummaryRepository;
    private final WeeklyCategorySummaryRepository weeklyCategorySummaryRepository;
    private final WeekOfYearUtils weekUtil;

    @Override
    public ResponseMonthReport bringMonthReport(String publicId){

        ResponseMonthReport report = new ResponseMonthReport();
        ZoneId KST = ZoneId.of("Asia/Seoul");
        LocalDate TODAY = LocalDate.now(KST);

        Period period = new Period();
        Meta meta = new Meta();
        MonthBudget monthBudget = new MonthBudget();

        User user = userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new EntityNotFoundException("User not found: " + publicId));

        LocalDate base = LocalDate.of(2025, 10, 12);
        LocalDate lastMonthFirstMonday = weekUtil.firstMondayOfPrevMonth(base);
        LocalDate lastMonthOfLastDate = weekUtil.lastSundayOfPrevMonthWeek(base);

        period.setStartDate(lastMonthFirstMonday);
        period.setEndDate(lastMonthOfLastDate);
        report.setPeriod(period);

        meta.setUserName(user.getName());
        meta.setDate(TODAY);
        meta.setCurrency("KRW");
        report.setMeta(meta);

        LocalDate today = LocalDate.now(KST);
        YearMonth lastMonth = YearMonth.from(base).minusMonths(1);

        // 지난달의 week_start들(오름차순)
        YearMonth ym = YearMonth.from(base).minusMonths(1); // 2025-08

        List<WeeklySummary> weeks =
                weeklySummaryRepository.findAllByUserAndWeekStartInYearMonth(
                        user.getId(), ym.getYear(), ym.getMonthValue()
                );

        List<weekDto> result = new ArrayList<>();
        Long totalMoney = 0L;
        for (WeeklySummary ws : weeks) {
            // 주차 카테고리 행들 가져오기 (category 즉시로딩됨)
            List<WeeklyCategorySummary> rows =
                    weeklyCategorySummaryRepository.findByWeeklySummary(ws);

            // 카테고리별 합계(Long 변환 정책은 필요에 맞게)
            Map<String, Long> sums = new LinkedHashMap<>();
            for (WeeklyCategorySummary r : rows) {
                String cat = r.getCategory().getCategory();
                long val = r.getAmount() == null ? 0L
                        : r.getAmount().setScale(0, RoundingMode.DOWN).longValue();
                sums.merge(cat, val, Long::sum);
                totalMoney += val;
            }

            List<WeeklySpendDto> weeklySpend = sums.entrySet().stream()
                    .map(e -> WeeklySpendDto.builder()
                            .category(e.getKey())
                            .total(e.getValue())
                            .build())
                    .toList();

            Period periodWeek = Period.builder()
                    .startDate(ws.getWeekStart())
                    .endDate(ws.getWeekStart().plusDays(6))
                    .build();

            result.add(weekDto.builder()
                    .period(periodWeek)
                    .weeklySpend(weeklySpend)
                    .weeklyTips(ws.getMent())
                    .build());
        }

        report.setWeeklyCategorySpend(result);

        Long monthlyBudget = budgetRepository.findMonthlyBudget(user.getId(), lastMonthFirstMonday)
        .map(BigDecimal::longValue)
        .orElse(0L);
        monthBudget.setMonthlyBudget(monthlyBudget);
        monthBudget.setMonthToDateSpend(totalMoney);
        report.setBudget(monthBudget);

        return report;
    }
}