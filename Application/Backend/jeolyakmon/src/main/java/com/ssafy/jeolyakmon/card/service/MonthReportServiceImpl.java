package com.ssafy.jeolyakmon.card.service;

import com.ssafy.jeolyakmon.budget.dto.response.Meta;
import com.ssafy.jeolyakmon.card.dto.Response.*;
import com.ssafy.jeolyakmon.card.repository.BudgetRepository;
import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.config.WeekOfYearUtils;
import com.ssafy.jeolyakmon.entity.User;
import com.ssafy.jeolyakmon.entity.WeeklySummary;
import com.ssafy.jeolyakmon.report.repository.WeeklySummaryRepository;
import io.lettuce.core.ScriptOutputType;
import jakarta.persistence.EntityNotFoundException;
import lombok.RequiredArgsConstructor;
import org.springframework.stereotype.Service;

import java.math.BigDecimal;
import java.time.LocalDate;
import java.time.ZoneId;
import java.util.*;

@Service
@RequiredArgsConstructor
public class MonthReportServiceImpl implements MonthReportService{

    private final CardService cardSerive;
    private final UserRepository userRepository;
    private final BudgetRepository budgetRepository;
    private final WeeklySummaryRepository weeklySummaryRepository;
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
        meta.setDate(base);
        meta.setCurrency("KRW");
        report.setMeta(meta);

        List<weekDto> weekCatSum = new LinkedList<>();
        List<LocalDate> mondays = WeekOfYearUtils.mondaysOfPrevMonth(base);
        Long totalMoney = 0L;
        for(LocalDate monday : mondays){

            Map<String, Long> sumByCat = new LinkedHashMap<>();
            LocalDate lastWeekEndDate = weekUtil.lastWeekEndDate(monday);
            System.out.println("monday : " + monday + " , lastWeekEndDate : " + lastWeekEndDate);
            List<DailySpendDto> dayRows = cardSerive.findDailySpend(user, monday, lastWeekEndDate);
            weekDto week = new weekDto();
            week.setPeriod(new Period(monday, lastWeekEndDate));

            for(DailySpendDto row : dayRows){
                if(row == null) continue;
                String category = row.getCategory();
                if(category == null) continue;
                Long cnt = (row.getAmount() == null) ? 0L : row.getAmount();
                totalMoney += cnt;
                sumByCat.merge(category, cnt, Long::sum);
            }

            List<WeeklySpendDto> weeklySpend = sumByCat.entrySet()
                    .stream()
                    .filter(e -> e.getValue() != null && e.getValue() > 0L)
                    .map(e -> WeeklySpendDto.builder()
                            .category(e.getKey())
                            .total(e.getValue())
                            .build())
                    .toList();
            week.setWeeklySpend(weeklySpend);

            String ment = weeklySummaryRepository
                    .findByUser_IdAndWeekStart(user.getId(), monday)
                    .map(WeeklySummary::getMent)
                    .orElse(null);
            week.setWeeklyTips(ment);
            weekCatSum.add(week);
        }

        Long monthlyBudget = budgetRepository.findMonthlyBudget(user.getId(), lastMonthFirstMonday)
                .map(BigDecimal::longValue)
                .orElse(0L);
        monthBudget.setMonthlyBudget(monthlyBudget);
        monthBudget.setMonthToDateSpend(totalMoney);
        report.setBudget(monthBudget);
        System.out.println("monthlyBudget : " + monthlyBudget);
        System.out.println("totalMoney : " + totalMoney);
        report.setWeeklyCategorySpend(weekCatSum);

        return report;
    }
}