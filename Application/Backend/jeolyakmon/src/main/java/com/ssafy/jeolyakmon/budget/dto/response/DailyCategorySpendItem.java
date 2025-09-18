package com.ssafy.jeolyakmon.budget.dto.response;

import com.fasterxml.jackson.annotation.JsonInclude;
import com.fasterxml.jackson.annotation.JsonProperty;
import lombok.Getter;
import lombok.Setter;

@Getter
@Setter
@JsonInclude(JsonInclude.Include.ALWAYS)
public class DailyCategorySpendItem {
    private String category;
    private Long amount;

    @JsonProperty("tx_count")
    private Integer txCount;

}
