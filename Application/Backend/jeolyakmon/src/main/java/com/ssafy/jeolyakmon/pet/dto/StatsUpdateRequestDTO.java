package com.ssafy.jeolyakmon.pet.dto;
import lombok.Data;


@Data
public class StatsUpdateRequestDTO {
    private int hp;
    private int atk;
    private int def;
    private int spd;
    private int crit;
}
