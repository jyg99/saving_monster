package com.ssafy.jeolyakmon.pet.dto;

import com.fasterxml.jackson.annotation.JsonFormat;
import com.ssafy.jeolyakmon.entity.Pet;
import lombok.Builder;
import lombok.Data;
import java.time.LocalDateTime;
import java.time.ZoneId;

@Data
@Builder
public class PetResponseDTO {
    private Long id;
    private Long userId;
    private String name;
    private String species;
    private int  stage;
    private int  aurasVisualTier;

    private LocalDateTime createdAt;

    private PetStatsDTO stats; // PetStats 정보
    private PetStatsDTO buffs; // Buff 정보

    // Entity를 DTO로 변환하는 정적 팩토리 메서드 (선택적)
    public static PetResponseDTO from(Pet pet) {
        // PetStats와 Buffs 엔티티가 있다는 가정 하에 로직 구현
        // PetStats stats = pet.getPetStats();
        // Buffs buffs = pet.getBuffs();
        LocalDateTime createdAtInSeoul = LocalDateTime.ofInstant(
                pet.getCreatedAt(),
                ZoneId.of("Asia/Seoul") // 한국 시간대를 기준으로 변환
        );

        return PetResponseDTO.builder()
                .id(pet.getId())
                .userId(pet.getUserId())
                .name(pet.getName())
                .species(pet.getSpecies())
                .stage(pet.getStage())
                .aurasVisualTier(pet.getAurasVisualTier())
                .createdAt(createdAtInSeoul)
                // .stats(PetStatsDto.builder().hp(stats.getHp())...build())
                // .buffs(PetStatsDto.builder().hp(buffs.getHp())...build())
                .build();
    }
}
