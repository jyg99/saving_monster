package com.ssafy.jeolyakmon.ai.dto;

import com.fasterxml.jackson.databind.annotation.JsonNaming;
import com.fasterxml.jackson.databind.PropertyNamingStrategies;
import lombok.*;

@Getter
@Setter
@Builder
@NoArgsConstructor
@AllArgsConstructor

public class PetInfoDTO {
    private String name;      // "dog"
    private String species;   // "dog"
    private Integer stage;    // 2
    private PetStatsDTO stats;
}