package com.ssafy.jeolyakmon.pet.dto;
import lombok.AllArgsConstructor;
import lombok.Data;
import lombok.Getter;
import lombok.Setter;


@Data
@Getter
@Setter
public class StatsUpdateRequestDTO {
    private int hp;
    private int atk;
    private int def;
    private int spd;
    private int crit;
}
