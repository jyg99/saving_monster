package com.ssafy.jeolyakmon.card.service;


import com.ssafy.jeolyakmon.budget.dto.response.Meta;
import com.ssafy.jeolyakmon.card.dto.Response.*;
import com.ssafy.jeolyakmon.card.repository.BudgetRepository;
import com.ssafy.jeolyakmon.card.repository.TransactionsRawRepository;
import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.config.WeekOfYearUtils;
import com.ssafy.jeolyakmon.entity.User;
import com.ssafy.jeolyakmon.report.repository.DailyAdviceRepository;
import jakarta.persistence.EntityNotFoundException;
import lombok.RequiredArgsConstructor;
import org.springframework.stereotype.Service;

import java.math.BigDecimal;
import java.time.DayOfWeek;
import java.time.LocalDate;
import java.time.ZoneId;
import java.util.*;

@Service
@RequiredArgsConstructor
public class WeekReportServiceImpl implements WeekReportService{

    private final WeekOfYearUtils weekUtil;
    private final CardService cardSerive;
    private final UserRepository userRepository;
    private final BudgetRepository budgetRepository;
    private final DailyAdviceRepository dailyAdviceRepository;
    private final TransactionsRawRepository tRawRepo;

    @Override
    public ResponseWeekReport bringWeekReport(String publicId){

        ZoneId KST = ZoneId.of("Asia/Seoul");
        LocalDate TODAY = LocalDate.now(KST);
        LocalDate thisMonth = LocalDate.now().withDayOfMonth(1);

        User user = userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new EntityNotFoundException("User not found: " + publicId));
        Period period = new Period();
        Meta meta = new Meta();
        WeekBudget weekBudget = new WeekBudget();
        ResponseWeekReport report = new ResponseWeekReport();

//        LocalDate startOfWeek = TODAY.with(java.time.temporal.TemporalAdjusters.previousOrSame(DayOfWeek.MONDAY));
//        LocalDate endOfWeek   = TODAY.with(java.time.temporal.TemporalAdjusters.nextOrSame(DayOfWeek.SUNDAY));

        LocalDate lastWeekStartDate = weekUtil.lastWeekStartDate(LocalDate.now(KST));
        LocalDate lastWeekEndDate = weekUtil.lastWeekEndDate(LocalDate.now(KST));

        period.setStartDate(lastWeekStartDate);
        period.setEndDate(lastWeekEndDate);
        report.setPeriod(period);

        meta.setUserName(user.getName());
        meta.setDate(TODAY);
        meta.setCurrency("KRW");
        report.setMeta(meta);

        List<DailySpendDto> dayRows = cardSerive.findDailySpend(user, lastWeekStartDate, lastWeekEndDate);
        report.setTransactions(dayRows);

        Long amount = tRawRepo.sumType1ByUserAndDateBetween(user.getId(), thisMonth , TODAY);

        Long monthBudget = budgetRepository.findMonthlyBudget(user.getId(), thisMonth)
                .map(BigDecimal::longValue)
                .orElse(0L);

        weekBudget.setMonthlyBudget(monthBudget);
        weekBudget.setMonthToDateSpend(amount);
        report.setBudget(weekBudget);


        List<TipsDto> tip = dailyAdviceRepository.findWeekAdvice(user.getId(),lastWeekStartDate, lastWeekEndDate);
        report.setDailyCategorySpend(tip);


        Map<String, Long> sumByCat = new LinkedHashMap<>();

        for(DailySpendDto row : dayRows){
            if(row == null) continue;
            String category = row.getCategory();
            if(category == null) continue;

            Long cnt = (row.getAmount() == null) ? 0L : row.getAmount();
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

        report.setWeeklySpend(weeklySpend);

        return report;
    }

}