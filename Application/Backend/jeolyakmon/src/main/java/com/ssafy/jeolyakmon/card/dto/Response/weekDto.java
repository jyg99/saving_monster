package com.ssafy.jeolyakmon.card.dto.Response;


import com.fasterxml.jackson.annotation.JsonProperty;
import lombok.*;

import java.util.List;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
public class weekDto {

    private Period period;

    @JsonProperty("weeklySpend")
    private List<WeeklySpendDto> weeklySpend;

    @JsonProperty("weeklyTips")
    private String weeklyTips;

}
