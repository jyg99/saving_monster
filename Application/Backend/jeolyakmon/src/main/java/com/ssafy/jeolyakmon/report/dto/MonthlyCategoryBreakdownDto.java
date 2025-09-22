package com.ssafy.jeolyakmon.report.dto;

import java.math.BigDecimal;
import lombok.Builder;
import lombok.Getter;

@Getter
@Builder
public class MonthlyCategoryBreakdownDto {
    private Long categoryId;
    private String categoryName;
    private BigDecimal amount;
    private BigDecimal prevAmount;
    private BigDecimal diff;
    private Double rate; // prev=0이면 null
}