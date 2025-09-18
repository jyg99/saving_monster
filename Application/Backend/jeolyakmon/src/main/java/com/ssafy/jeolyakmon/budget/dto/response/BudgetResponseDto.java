package com.ssafy.jeolyakmon.budget.dto.response;


import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
public class BudgetResponseDto {

    private Long id;
    private Long monthBudget;
    private Long monthToDateSpend;


}
