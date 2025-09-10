package com.ssafy.jeolyakmon.pet.dto;

import lombok.Getter;
import lombok.NoArgsConstructor;

@Getter
@NoArgsConstructor
public class StatsCreateRequestDTO {
    private int hp;
    private int atk;
    private int def;
    private int spd;
    private double crit;
}
