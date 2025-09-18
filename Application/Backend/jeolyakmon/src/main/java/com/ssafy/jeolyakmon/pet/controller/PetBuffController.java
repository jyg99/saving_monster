package com.ssafy.jeolyakmon.pet.controller;

import com.ssafy.jeolyakmon.pet.dto.BuffCreateRequestDTO; // 버프 생성용 DTO (생성 필요)
import com.ssafy.jeolyakmon.pet.dto.BuffResponseDTO;      // 버프 응답용 DTO (생성 필요)
import com.ssafy.jeolyakmon.pet.dto.BuffUpdateRequestDTO; // 버프 수정용 DTO (생성 필요)
import com.ssafy.jeolyakmon.pet.service.PetBuffService;   // 버프 서비스 (생성 필요)
import lombok.RequiredArgsConstructor;
import org.springframework.http.HttpStatus;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;

@RestController
@RequiredArgsConstructor
@RequestMapping("/api/pets/{publicId}/buffs")
public class PetBuffController {

    private final PetBuffService petBuffService;

    /**
     * 펫 버프 생성
     * POST /api/pets/{publicId}/buffs/{petId}
     */
    @PostMapping("/{petId}")
    public ResponseEntity<BuffResponseDTO> createPetBuff(
            @PathVariable String publicId,
            @PathVariable Long petId)
            { // 버프 생성에 필요한 정보를 DTO로 받음

        BuffResponseDTO createdBuff = petBuffService.createPetBuff(publicId, petId);

        // 생성 성공 시 201 Created 상태 코드와 함께 응답
        return ResponseEntity.status(HttpStatus.CREATED).body(createdBuff);
    }

    /**
     * 펫 버프 조회
     * GET /api/pets/{publicId}/buffs/{petId}
     */
    @GetMapping("/{petId}")
    public ResponseEntity<BuffResponseDTO> getPetBuff(
            @PathVariable String publicId,
            @PathVariable Long petId) {

        BuffResponseDTO buff = petBuffService.getPetBuff(publicId, petId);
        return ResponseEntity.ok(buff);
    }

    /**
     * 펫 버프 수정
     * PUT /api/pets/{publicId}/buffs/{petId}
     * 로직 변경되어 현재 사용하지 않음!
     */
    @PutMapping("/{petId}")
    public ResponseEntity<BuffResponseDTO> updatePetBuff(
            @PathVariable String publicId,
            @PathVariable Long petId,
            @RequestBody BuffUpdateRequestDTO requestDTO) {

        BuffResponseDTO updatedBuff = petBuffService.updatePetBuff(publicId, petId, requestDTO);
        return ResponseEntity.ok(updatedBuff);
    }
}
