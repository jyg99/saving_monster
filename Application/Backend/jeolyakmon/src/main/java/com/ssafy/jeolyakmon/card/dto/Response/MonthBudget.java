package com.ssafy.jeolyakmon.card.dto.Response;

import lombok.*;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
public class MonthBudget {

    private Long monthlyBudget;
    private Long monthToDateSpend;

}
