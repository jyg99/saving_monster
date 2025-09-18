package com.ssafy.jeolyakmon.card.dto.Response;

import lombok.*;

import java.time.LocalDate;
import java.time.LocalDateTime;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
public class DaySpendDto {

    private LocalDateTime spendTime;
    private String merchantName;
    private Long amount;
    private String catType;

    public DaySpendDto(LocalDate date, String catType, Long amount) {
        this.spendTime = (date == null) ? null : date.atStartOfDay();
        this.merchantName = null;
        this.amount = amount;
        this.catType = catType;
    }

}
