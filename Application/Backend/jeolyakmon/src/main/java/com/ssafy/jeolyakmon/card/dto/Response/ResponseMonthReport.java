package com.ssafy.jeolyakmon.card.dto.Response;

import com.fasterxml.jackson.annotation.JsonProperty;
import com.ssafy.jeolyakmon.budget.dto.response.Meta;
import lombok.*;

import java.util.List;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
public class ResponseMonthReport {

    private Period period;

    private Meta meta;

    private MonthBudget budget;

    @JsonProperty("weekly")
    private List<weekDto> weeklyCategorySpend;


}
