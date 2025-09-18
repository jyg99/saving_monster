package com.ssafy.jeolyakmon.pet.service;

import com.ssafy.jeolyakmon.entity.Pet;
import com.ssafy.jeolyakmon.entity.PetStat;
import com.ssafy.jeolyakmon.pet.dto.StatsCreateRequestDTO;
import com.ssafy.jeolyakmon.pet.dto.StatsResponseDTO;
import com.ssafy.jeolyakmon.pet.dto.StatsUpdateRequestDTO;
import com.ssafy.jeolyakmon.pet.repository.PetRepository;
import com.ssafy.jeolyakmon.pet.repository.PetStatsRepository;
import lombok.RequiredArgsConstructor;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.time.Instant;
import java.time.LocalDateTime;
import java.time.ZoneId;

@Service
@RequiredArgsConstructor
@Transactional(readOnly = true)
public class PetStatsServiceImpl implements PetStatsService {
    private final PetStatsRepository petStatsRepository;
    private final PetRepository petRepository;
    @Override
    @Transactional
    public StatsResponseDTO createPetStats(String publicId, Long petId) {
        // 1. petId로 Pet 엔티티를 조회
        Pet pet = petRepository.findByPetIdAndUserPublicId(petId,publicId)
            .orElseThrow(() -> new IllegalArgumentException("해당 펫을 찾을 수 없습니다."));

         if (petStatsRepository.findByPets_Id(petId).isPresent()) {
             throw new IllegalStateException("이미 스탯 정보가 존재합니다.");
         }

        PetStat newPetStat = PetStat.builder()
                .pets(pet)
                .hp(50)
                .atk(10)
                .def(1)
                .spd(10)
                .crit(0)
                .updatedAt(Instant.now())
                .build();

        // --- 3. 데이터베이스 저장 ---
        // ★★★ Repository를 통해 엔티티를 DB에 저장합니다.
        PetStat savedPetStat = petStatsRepository.save(newPetStat);

        return StatsResponseDTO.from(savedPetStat);
    }

    @Override
    // 1. 메서드 시그니처에 userId 파라미터 추가
    public StatsResponseDTO getPetStats(String publicId, Long petId) {

        if (!petRepository.existsByPetIdAndUserPublicId(petId, publicId)) {
            throw new IllegalArgumentException("해당 펫을 찾을 수 없거나 소유권이 없습니다.");
        }
        PetStat petStats = petStatsRepository.findByPets_Id(petId)
                .orElseThrow(() -> new IllegalArgumentException("해당 펫의 스탯 정보를 찾을 수 없습니다. petId=" + petId));

        // 아래 로직은 기존과 동일
        return StatsResponseDTO.builder()
                .petId(petStats.getPets().getId())
                .hp(petStats.getHp())
                .atk(petStats.getAtk())
                .def(petStats.getDef())
                .spd(petStats.getSpd())
                .crit(petStats.getCrit())
                .updatedAt(LocalDateTime.ofInstant(petStats.getUpdatedAt(), ZoneId.systemDefault()))
                .build();
    }

    @Override
    @Transactional
    // 1. 메서드 시그니처에 userId 파라미터 추가
    public StatsResponseDTO updatePetStats(String publicId, Long petId, StatsUpdateRequestDTO requestDto) {
        if (!petRepository.existsByPetIdAndUserPublicId(petId, publicId)) {
            throw new IllegalArgumentException("해당 펫을 찾을 수 없거나 소유권이 없습니다.");
        }
        PetStat petStats = petStatsRepository.findByPets_Id(petId)
                .orElseThrow(() -> new IllegalArgumentException("해당 펫의 스탯 정보를 찾을 수 없습니다. petId=" + petId));

        petStats.updateStats(
                petStats.getHp()+requestDto.getHp(),
                petStats.getAtk()+requestDto.getAtk(),
                petStats.getDef()+requestDto.getDef(),
                petStats.getSpd()+requestDto.getSpd(),
                petStats.getCrit()+requestDto.getCrit()
        );

        // 변경 감지(Dirty Checking)에 의해 트랜잭션 종료 시 자동 업데이트됨
        return StatsResponseDTO.builder()
                .petId(petStats.getPets().getId())
                .hp(petStats.getHp())
                .atk(petStats.getAtk())
                .def(petStats.getDef())
                .spd(petStats.getSpd())
                .crit(petStats.getCrit())
                .updatedAt(LocalDateTime.ofInstant(petStats.getUpdatedAt(), ZoneId.systemDefault()))
                .build();
    }


}
