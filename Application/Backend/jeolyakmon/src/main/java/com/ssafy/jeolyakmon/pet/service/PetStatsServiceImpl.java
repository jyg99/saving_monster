package com.ssafy.jeolyakmon.pet.service;

import com.ssafy.jeolyakmon.entity.PetStat;
import com.ssafy.jeolyakmon.pet.dto.StatsResponseDTO;
import com.ssafy.jeolyakmon.pet.dto.StatsUpdateRequestDTO;
import com.ssafy.jeolyakmon.pet.repository.PetStatsRepository;
import lombok.RequiredArgsConstructor;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.time.LocalDateTime;

@Service
@RequiredArgsConstructor
@Transactional(readOnly = true)
public class PetStatsServiceImpl {
    private final PetStatsRepository petStatsRepository;

    public StatsResponseDTO getPetStats(Long petId) {
        PetStat petStats = petStatsRepository.findByPetId(petId)
                .orElseThrow(() -> new IllegalArgumentException("해당 펫의 스탯 정보를 찾을 수 없습니다. petId=" + petId));

        return StatsResponseDTO.builder()
                .petId(petStats.getPets().getId())
                .hp(petStats.getHp())
                .atk(petStats.getAtk())
                // ... 나머지 필드
                .updatedAt(LocalDateTime.from(petStats.getUpdatedAt()))
                .build();
    }

    @Transactional
    public StatsResponseDTO updatePetStats(Long petId, StatsUpdateRequestDTO requestDto) {
        PetStat petStats = petStatsRepository.findByPetId(petId)
                .orElseThrow(() -> new IllegalArgumentException("해당 펫의 스탯 정보를 찾을 수 없습니다. petId=" + petId));

        petStats.updateStats(
                requestDto.getHp(),
                requestDto.getAtk(),
                requestDto.getDef(),
                requestDto.getSpd(),
                requestDto.getCrit()
        );

        // 변경 감지(Dirty Checking)에 의해 트랜잭션 종료 시 자동 업데이트됨
        return StatsResponseDTO.builder()
                .petId(petStats.getPets().getId())
                .hp(petStats.getHp())
                .atk(petStats.getAtk())
                // ... 나머지 필드
                .updatedAt(LocalDateTime.from(petStats.getUpdatedAt()))
                .build();
    }
}
