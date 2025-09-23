package com.ssafy.jeolyakmon.pet.dto;

import com.ssafy.jeolyakmon.entity.Buff;
import lombok.Builder;
import lombok.Getter;

import java.time.Instant;
import java.time.LocalDateTime;

@Getter
@Builder
public class BuffResponseDTO {

    private Long petId;
    private int hp;
    private int atk;
    private int def;
    private int spd;
    private int crit;
    private LocalDateTime updatedAt;

    public static BuffResponseDTO from(Buff buff) {
        if (buff == null) {
            return null;
        }
        return BuffResponseDTO.builder()
                .petId(buff.getPets() != null ? buff.getPets().getId() : null)
                .hp(buff.getHp())
                .atk(buff.getAtk())
                .def(buff.getDef())
                .spd(buff.getSpd())
                .crit(buff.getCrit())
                .updatedAt(buff.getUpdatedAt())
                .build();
    }
}
