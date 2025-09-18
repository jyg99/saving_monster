package com.ssafy.jeolyakmon.card.dto.Response;

import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

import java.time.LocalDate;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
public class BudgetResponseDto {

    private int income;
    private int totalMonthBudget;
    private int dayIncomeBudget;
    private int weekIncomeBudget;

}
