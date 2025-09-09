package com.ssafy.jeolyakmon.pet.dto;
import lombok.Builder;
import lombok.Data;
import java.time.LocalDateTime;
@Data
@Builder
public class StatsResponseDTO {
    private Long petId;
    private int hp;
    private int atk;
    private int def;
    private int spd;
    private int crit;
    private LocalDateTime updatedAt;
}

