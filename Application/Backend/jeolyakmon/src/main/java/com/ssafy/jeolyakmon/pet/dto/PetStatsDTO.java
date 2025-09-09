package com.ssafy.jeolyakmon.pet.dto;

import lombok.Builder;
import lombok.Data;

@Data
@Builder
public class PetStatsDTO {
    private int hp;
    private int atk;
    private int def;
    private int spd;
    private int crit;
}
