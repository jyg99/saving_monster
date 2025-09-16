package com.ssafy.jeolyakmon.pet.controller;

import com.ssafy.jeolyakmon.pet.dto.StatsCreateRequestDTO;
import com.ssafy.jeolyakmon.pet.dto.StatsResponseDTO;
import com.ssafy.jeolyakmon.pet.dto.StatsUpdateRequestDTO;
import com.ssafy.jeolyakmon.pet.service.PetStatsService;
import lombok.RequiredArgsConstructor;
import org.springframework.http.HttpStatus;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;

@RestController
@RequiredArgsConstructor
// 1. 공통 경로를 /api/pets/{userId}/stats 로 변경
@RequestMapping("/api/pets/{publicId}/stats")
public class PetStatController {

    private final PetStatsService petStatsService;


    /**
     * 펫 스탯 생성
     * POST /api/pets/{publicId}/stats/{petId}
     */
    @PostMapping("/{petId}")
    public ResponseEntity<StatsResponseDTO> createPetStats(
            @PathVariable String publicId,
            @PathVariable Long petId) { // 생성용 DTO 사용

        StatsResponseDTO createdStats = petStatsService.createPetStats(publicId, petId);

        // 생성 성공 시 201 Created 상태 코드와 함께 응답
        return ResponseEntity.status(HttpStatus.CREATED).body(createdStats);
    }
    /**
     * 펫 스탯 조회
     * 최종 URL: GET /api/pets/{publicId}/stats/{petId}
     */
    // 2. 메서드 경로에 /{petId} 추가
    @GetMapping("/{petId}")
    public ResponseEntity<StatsResponseDTO> getPetStats(
            @PathVariable String publicId,
            @PathVariable Long petId) {
        // 서비스 호출 시 userId와 petId를 모두 전달
        StatsResponseDTO stats = petStatsService.getPetStats(publicId, petId);
        return ResponseEntity.ok(stats);
    }

    /**
     * 펫 스탯 수정
     * 최종 URL: PUT /api/pets/{publicId}/stats/{petId}
     */
    // 2. 메서드 경로에 /{petId} 추가
    @PutMapping("/{petId}")
    public ResponseEntity<StatsResponseDTO> updatePetStats(
            @PathVariable String publicId,
            @PathVariable Long petId,
            @RequestBody StatsUpdateRequestDTO requestDTO) {
        // 서비스 호출 시 userId와 petId를 모두 전달
        StatsResponseDTO updatedStats = petStatsService.updatePetStats(publicId, petId, requestDTO);
        return ResponseEntity.ok(updatedStats);
    }


}
