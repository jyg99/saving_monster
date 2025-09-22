package com.ssafy.jeolyakmon.report.dto;

import java.math.BigDecimal;
import java.time.LocalDate;
import java.util.List;
import lombok.Builder;
import lombok.Getter;

@Getter
@Builder
public class MonthlyReportDto {
    private LocalDate monthStart;     // 2025-09-01
    private LocalDate monthEnd;       // 2025-09-30
    private Integer monthOfYear;      // 9
    private BigDecimal monthlyBudget; // budgets에서 가져오면 매칭
    private BigDecimal total;
    private BigDecimal previousTotal;
    private BigDecimal difference;
    private Double rate;
    private String ment;
    private List<MonthlyCategoryBreakdownDto> categories;
}