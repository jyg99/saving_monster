package com.ssafy.jeolyakmon.budget.dto.response;


import com.fasterxml.jackson.annotation.JsonInclude;
import com.fasterxml.jackson.annotation.JsonProperty;
import com.ssafy.jeolyakmon.card.dto.Response.DaySpendDto;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;
import java.util.*;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@JsonInclude(JsonInclude.Include.ALWAYS)
public class BudgetResponse {
    private Meta meta;
    private AnalyzeBudget budget;


    @JsonProperty("daily_category_spend")
    private List<DailyCategorySpendItem> dailyCategorySpend;

    @JsonProperty("transactions")
    private List<DaySpendDto> transactions;

}

