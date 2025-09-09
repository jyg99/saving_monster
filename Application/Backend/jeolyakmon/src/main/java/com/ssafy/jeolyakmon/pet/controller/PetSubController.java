package com.ssafy.jeolyakmon.pet.controller;

import com.ssafy.jeolyakmon.pet.dto.PetStatsDTO;
import com.ssafy.jeolyakmon.pet.dto.StatsResponseDTO;
import com.ssafy.jeolyakmon.pet.dto.StatsUpdateRequestDTO;
import com.ssafy.jeolyakmon.pet.service.BuffService;
import com.ssafy.jeolyakmon.pet.service.PetStatsService;
import lombok.RequiredArgsConstructor;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;

@RestController
@RequiredArgsConstructor
@RequestMapping("/api/pets/{petId}") // 공통 경로
public class PetSubController {

    private final PetStatsService petStatsService;
    private final BuffService buffsService; // 버프 서비스도 주입

    // 펫 스탯 조회 (GET /api/pets/{petId}/stats)
    @GetMapping("/stats")
    public ResponseEntity<StatsResponseDTO> getPetStats(@PathVariable Long petId) {
        StatsResponseDTO stats = petStatsService.getPetStats(petId);
        return ResponseEntity.ok(stats);
    }

    // 펫 스탯 수정 (PUT /api/pets/{petId}/stats)
    @PutMapping("/stats")
    public ResponseEntity<StatsResponseDTO> updatePetStats(@PathVariable Long petId, @RequestBody StatsUpdateRequestDTO requestDTO) {
        StatsResponseDTO updatedStats = petStatsService.updatePetStats(petId, requestDTO);
        return ResponseEntity.ok(updatedStats);
    }

    // 펫 버프 조회 (GET /api/pets/{petId}/buffs)
    @GetMapping("/buffs")
    public ResponseEntity<PetStatsDTO> getPetBuffs(@PathVariable Long petId) {
        return ResponseEntity.ok(buffsService.getPetBuffs(petId));
    }

    // 펫 버프 수정 (PUT /api/pets/{petId}/buffs)
    @PutMapping("/buffs")
    public ResponseEntity<PetStatsDTO> updatePetBuffs(
            @PathVariable Long petId,
            @RequestBody PetStatsDTO requestDto // 타입을 PetStatsDto로 변경
    ) {
        // 서비스 메서드에 동일한 타입의 DTO를 전달
        PetStatsDTO updatedBuffs = buffsService.updatePetBuffs(petId, requestDto);
        return ResponseEntity.ok(updatedBuffs);
    }
}
