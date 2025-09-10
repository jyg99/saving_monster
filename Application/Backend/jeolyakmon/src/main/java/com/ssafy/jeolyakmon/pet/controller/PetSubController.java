package com.ssafy.jeolyakmon.pet.controller;

import com.ssafy.jeolyakmon.pet.dto.PetStatsDTO;
import com.ssafy.jeolyakmon.pet.dto.StatsResponseDTO;
import com.ssafy.jeolyakmon.pet.dto.StatsUpdateRequestDTO;
import com.ssafy.jeolyakmon.pet.service.PetStatsService;
import lombok.RequiredArgsConstructor;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;

@RestController
@RequiredArgsConstructor
@RequestMapping("/api/pets/{petId}") // 공통 경로
public class PetSubController {

    private final PetStatsService petStatsService;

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


}
