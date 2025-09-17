package com.ssafy.jeolyakmon.card.dto.Request;

import lombok.*;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
public class DaySpendDto {

    private Long amount;
    private String spendTime;
    private String catType;
    private String merchantName;
}
