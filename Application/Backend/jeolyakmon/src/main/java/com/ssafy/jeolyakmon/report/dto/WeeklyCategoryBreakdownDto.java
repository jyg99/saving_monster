package com.ssafy.jeolyakmon.report.dto;

import java.math.BigDecimal;
import lombok.*;

@Getter
@Setter
@Builder
@AllArgsConstructor
@NoArgsConstructor
public class WeeklyCategoryBreakdownDto {
    private Long categoryId;
    private String categoryName;     // 필요 시 채우기(옵션)
    private BigDecimal amount;      // 이번 주
    private BigDecimal prevAmount;  // 전주
    private BigDecimal diff;        // amount - prevAmount
    private Double rate;            // 증감률 (prev=0 → null)
}
