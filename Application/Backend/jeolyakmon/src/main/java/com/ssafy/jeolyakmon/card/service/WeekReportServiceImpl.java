package com.ssafy.jeolyakmon.card.service;


import com.ssafy.jeolyakmon.budget.dto.response.Meta;
import com.ssafy.jeolyakmon.card.dto.Response.*;
import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.entity.User;
import jakarta.persistence.EntityNotFoundException;
import lombok.RequiredArgsConstructor;
import org.springframework.stereotype.Service;

import java.time.DayOfWeek;
import java.time.LocalDate;
import java.time.ZoneId;
import java.util.*;

@Service
@RequiredArgsConstructor
public class WeekReportServiceImpl implements WeekReportService{

    private final CardService cardSerive;
    private final UserRepository userRepository;

    @Override
    public ResponseWeekReport bringWeekReport(String publicId){

        ZoneId KST = ZoneId.of("Asia/Seoul");
        LocalDate TODAY = LocalDate.now(KST);

        User user = userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new EntityNotFoundException("User not found: " + publicId));
        Period period = new Period();
        Meta meta = new Meta();
        WeekBudget weekBudget = new WeekBudget();
        ResponseWeekReport report = new ResponseWeekReport();

        LocalDate startOfWeek = TODAY.with(java.time.temporal.TemporalAdjusters.previousOrSame(DayOfWeek.MONDAY));
        LocalDate endOfWeek   = TODAY.with(java.time.temporal.TemporalAdjusters.nextOrSame(DayOfWeek.SUNDAY));



        period.setEndDate(startOfWeek);
        period.setStartDate(endOfWeek);
        report.setPeriod(period);

        meta.setUserName(user.getName());
        meta.setDate(TODAY);
        meta.setCurrency("KRW");
        report.setMeta(meta);




        List<DailySpendDto> dayRows = cardSerive.findDailySpend(user, startOfWeek, endOfWeek);
        report.setTransactions(dayRows);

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
