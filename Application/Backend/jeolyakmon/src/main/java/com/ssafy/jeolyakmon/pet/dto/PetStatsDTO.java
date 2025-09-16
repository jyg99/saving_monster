package com.ssafy.jeolyakmon.pet.dto;

import com.ssafy.jeolyakmon.entity.Buff;
import com.ssafy.jeolyakmon.entity.PetStat; // PetStat으로 이름이 통일되었다고 가정
import com.fasterxml.jackson.annotation.JsonInclude;
import lombok.AllArgsConstructor;
import lombok.Builder;
import lombok.Data;
import lombok.NoArgsConstructor;

import java.time.LocalDateTime;

@Data
@Builder
@NoArgsConstructor
@AllArgsConstructor
@JsonInclude(JsonInclude.Include.NON_NULL)
public class PetStatsDTO {

    // --- 필드 ---
    private int hp;
    private int atk;
    private int def;
    private int spd;
    private int crit;
    private Long petId;
    private LocalDateTime updatedAt;

    // --- 정적 팩토리 메서드 ---

    /**
     * PetStat 엔티티를 PetStatsDTO로 변환합니다.
     */
    public static PetStatsDTO from(PetStat petStat) {
        if (petStat == null) return null;
        return PetStatsDTO.builder()
                .petId(petStat.getPets().getId())
                .hp(petStat.getHp())
                .atk(petStat.getAtk())
                .def(petStat.getDef())
                .spd(petStat.getSpd())
                .crit(petStat.getCrit())
                .updatedAt(LocalDateTime.from(petStat.getUpdatedAt()))
                .build();
    }

    /**
     * Buff 엔티티를 PetStatsDTO로 변환합니다. (새로 추가된 부분)
     */
    public static PetStatsDTO from(Buff buffs) {
        if (buffs == null) return null;
        return PetStatsDTO.builder()
                .petId(buffs.getPets().getId())
                .hp(buffs.getHp())
                .atk(buffs.getAtk())
                .def(buffs.getDef())
                .spd(buffs.getSpd())
                .crit(buffs.getCrit())
                .updatedAt(LocalDateTime.from(buffs.getUpdatedAt()))
                .build();
    }
}
