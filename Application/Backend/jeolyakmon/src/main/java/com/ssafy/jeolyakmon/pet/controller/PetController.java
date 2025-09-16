package com.ssafy.jeolyakmon.pet.controller;

import com.ssafy.jeolyakmon.pet.dto.PetCreateRequestsDTO;
import com.ssafy.jeolyakmon.pet.dto.PetResponseDTO;
import com.ssafy.jeolyakmon.pet.dto.PetUpdateRequestsDTO;
import com.ssafy.jeolyakmon.pet.service.PetService;
import lombok.RequiredArgsConstructor;
import org.springframework.http.HttpStatus;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;

import java.util.List;

@RestController
@RequiredArgsConstructor
@RequestMapping("/api/pets") // API의 기본 경로
public class PetController {

    private final PetService petService;

    /**
     * 특정 사용자의 펫 생성
     * POST /api/pets/{userId}
     */
    @PostMapping("/{userId}")
    public ResponseEntity<PetResponseDTO> createPet(
            @PathVariable Long userId,
            @RequestBody PetCreateRequestsDTO requestDto) {
        PetResponseDTO createdPet = petService.createPet(userId, requestDto);
        return ResponseEntity.status(HttpStatus.CREATED).body(createdPet);
    }

    /**
     * 특정 사용자의 모든 펫 목록 조회
     * GET /api/pets/{userId}
     */
    @GetMapping("/{userId}")
    public ResponseEntity<List<PetResponseDTO>> getPetsByUserId(@PathVariable Long userId) {
        List<PetResponseDTO> pets = petService.findPetsByUserId(userId);
        return ResponseEntity.ok(pets);
    }

    /**
     * 특정 사용자의 특정 펫 정보 조회
     * GET /api/pets/{userId}/{petId}
     */
    @GetMapping("/{userId}/{petId}")
    public ResponseEntity<PetResponseDTO> getPetById(
            @PathVariable Long userId,
            @PathVariable Long petId) {
        PetResponseDTO pet = petService.findPetByUserIdAndPetId(userId, petId);
        return ResponseEntity.ok(pet);
    }

    /**
     * 특정 사용자의 특정 펫 정보 수정
     * PUT /api/pets/{userId}/{petId}
     */
    @PutMapping("/{userId}/{petId}")
    public ResponseEntity<PetResponseDTO> updatePet(
            @PathVariable Long userId,
            @PathVariable Long petId,
            @RequestBody PetUpdateRequestsDTO requestDto) {
        PetResponseDTO updatedPet = petService.updatePet(userId, petId, requestDto);
        return ResponseEntity.ok(updatedPet);
    }

    /**
     * 특정 사용자의 특정 펫 삭제
     * DELETE /api/pets/{userId}/{petId}
     */
    @DeleteMapping("/{userId}/{petId}")
    public ResponseEntity<Void> deletePet(
            @PathVariable Long userId,
            @PathVariable Long petId) {
        petService.deletePet(userId, petId);
        return ResponseEntity.noContent().build();
    }
}
