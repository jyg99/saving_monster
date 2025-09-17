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
     * POST /api/pets/{publicId}
     */
    @PostMapping("/{publicId}")
    public ResponseEntity<PetResponseDTO> createPet(
            @PathVariable String  publicId,
            @RequestBody PetCreateRequestsDTO requestDto) {
        PetResponseDTO createdPet = petService.createPet(publicId, requestDto);
        return ResponseEntity.status(HttpStatus.CREATED).body(createdPet);
    }

    /**
     * 특정 사용자의 모든 펫 목록 조회
     * GET /api/pets/{publicId}
     */
    @GetMapping("/{publicId}")
    public ResponseEntity<List<PetResponseDTO>> getPetsByUserId(@PathVariable String publicId) {
        List<PetResponseDTO> pets = petService.findPetsByPublicId(publicId);
        return ResponseEntity.ok(pets);
    }

    /**
     * 특정 사용자의 특정 펫 정보 조회
     * GET /api/pets/{publicId}/{petId}
     */
    @GetMapping("/{publicId}/{petId}")
    public ResponseEntity<PetResponseDTO> getPetById(
            @PathVariable String publicId,
            @PathVariable Long petId) {
        PetResponseDTO pet = petService.findPetByPublicIdAndPetId(publicId, petId);
        return ResponseEntity.ok(pet);
    }

    /**
     * 특정 사용자의 특정 펫 정보 수정
     * PUT /api/pets/{publicId}/{petId}
     */
    @PutMapping("/{publicId}/{petId}")
    public ResponseEntity<PetResponseDTO> updatePet(
            @PathVariable String publicId,
            @PathVariable Long petId,
            @RequestBody PetUpdateRequestsDTO requestDto) {
        PetResponseDTO updatedPet = petService.updatePet(publicId, petId, requestDto);
        return ResponseEntity.ok(updatedPet);
    }

    /**
     * 특정 사용자의 특정 펫 삭제
     * DELETE /api/pets/{publicId}/{petId}
     */
    @DeleteMapping("/{publicId}/{petId}")
    public ResponseEntity<Void> deletePet(
            @PathVariable String publicId,
            @PathVariable Long petId) {
        petService.deletePet(publicId, petId);
        return ResponseEntity.noContent().build();
    }
}
