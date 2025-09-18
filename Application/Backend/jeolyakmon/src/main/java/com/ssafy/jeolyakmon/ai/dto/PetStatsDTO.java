package com.ssafy.jeolyakmon.ai.dto;

import lombok.*;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
public class PetStatsDTO {
    private Integer hp;
    private Integer atk;
    private Integer def;
    private Integer spd;
    private Integer crit;
}
