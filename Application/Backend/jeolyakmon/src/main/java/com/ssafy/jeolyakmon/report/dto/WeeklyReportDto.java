package com.ssafy.jeolyakmon.report.dto;

import java.math.BigDecimal;
import java.time.LocalDate;
import java.util.List;
import lombok.*;

@Getter
@Setter
@Builder
@AllArgsConstructor
@NoArgsConstructor
public class WeeklyReportDto {

    private BigDecimal weeklyBudget;      // 주 예산 (월 예산 / 4)

    private LocalDate weekStart;     // 월요일
    private LocalDate weekEnd;       // weekStart.plusDays(6)
    private int weekOfMonth;         // 월 기준 주차

    private BigDecimal total;        // 이번 주 총합
    private BigDecimal previousTotal;// 전주 총합
    private BigDecimal difference;   // total - previousTotal
    private Double rate;             // 증감률(전주 0이면 null)

    private String ment;             // AI/규칙 기반 요약 멘트
    private List<WeeklyCategoryBreakdownDto> categories;
}