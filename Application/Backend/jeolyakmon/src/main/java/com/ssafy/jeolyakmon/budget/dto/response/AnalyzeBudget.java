package com.ssafy.jeolyakmon.budget.dto.response;

import com.fasterxml.jackson.annotation.JsonInclude;
import com.fasterxml.jackson.annotation.JsonProperty;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@JsonInclude(JsonInclude.Include.ALWAYS)
public class AnalyzeBudget {
    private Integer monthlyBudget;
    private Long monthToDateSpend;

    @JsonProperty("yDailyBudget")
    private Integer yDailyBudget;

    @JsonProperty("yDailySpend")
    private Integer yDailySpend;

    public AnalyzeBudget(Integer monthlyBudget, Long monthToDateSpend) {
        this.monthlyBudget = monthlyBudget;
        this.monthToDateSpend = monthToDateSpend;
    }

}
