package com.ssafy.jeolyakmon.card.dto.Response;

import com.fasterxml.jackson.annotation.JsonProperty;
import com.ssafy.jeolyakmon.budget.dto.response.AnalyzeBudget;
import com.ssafy.jeolyakmon.budget.dto.response.DailyCategorySpendItem;
import com.ssafy.jeolyakmon.budget.dto.response.Meta;
import com.ssafy.jeolyakmon.entity.Budget;
import lombok.*;

import java.util.List;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
public class ResponseWeekReport {

    private Period period;

    private Meta meta;

    private WeekBudget budget;

    @JsonProperty("tips")
    private List<TipsDto> dailyCategorySpend;

    @JsonProperty("dailySpend")
    private List<DailySpendDto> transactions;

    @JsonProperty("weeklySpend")
    private List<WeeklySpendDto> weeklySpend;
}