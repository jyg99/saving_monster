package com.ssafy.jeolyakmon.pet.dto;
import com.ssafy.jeolyakmon.entity.PetStat;
import lombok.Builder;
import lombok.Data;
import java.time.LocalDateTime;
import java.time.ZoneId;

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

    public static StatsResponseDTO from(PetStat petStat) {
        // 1. 방어 로직: 파라미터로 받은 엔티티가 null일 경우, null을 반환합니다.
        if (petStat == null) {
            return null;
        }
        LocalDateTime createdAtInSeoul = LocalDateTime.ofInstant(
                petStat.getUpdatedAt(),
                ZoneId.of("Asia/Seoul") // 한국 시간대를 기준으로 변환
        );
        // 2. Builder를 사용하여 필드 값을 복사합니다.
        return StatsResponseDTO.builder()
                // PetStat에 연관된 Pet 객체가 null일 수 있으므로, Null 체크 후 ID를 가져옵니다.
                .petId(petStat.getPets() != null ? petStat.getPets().getId() : null)
                .hp(petStat.getHp())
                .atk(petStat.getAtk())
                .def(petStat.getDef())
                .spd(petStat.getSpd())
                .crit(petStat.getCrit())
                .updatedAt(createdAtInSeoul)
                .build();
    }

}

