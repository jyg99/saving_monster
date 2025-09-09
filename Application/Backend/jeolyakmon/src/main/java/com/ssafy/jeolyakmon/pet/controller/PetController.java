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
@RequestMapping("/api/pets") // API 경로 접두사 설정
public class PetController {

    private final PetService petService;

    // 펫 생성 (POST /api/pets)
    @PostMapping
    public ResponseEntity<PetResponseDTO> createPet(@RequestBody PetCreateRequestsDTO requestDto) {
        PetResponseDTO createdPet = petService.createPet(requestDto);
        return ResponseEntity.status(HttpStatus.CREATED).body(createdPet);
    }

    // 특정 펫 정보 조회 (GET /api/pets/{petId})
    @GetMapping("/{petId}")
    public ResponseEntity<PetResponseDTO> getPetById(@PathVariable Long petId) {
        PetResponseDTO pet = petService.findPetById(petId);
        return ResponseEntity.ok(pet);
    }

    // 특정 사용자의 모든 펫 목록 조회 (GET /api/pets?userId={userId})
    @GetMapping
    public ResponseEntity<List<PetResponseDTO>> getPetsByUserId(@RequestParam Long userId) {
        List<PetResponseDTO> pets = petService.findPetsByUserId(userId);
        return ResponseEntity.ok(pets);
    }

    // 펫 정보 수정 (PUT /api/pets/{petId})
    @PutMapping("/{petId}")
    public ResponseEntity<PetResponseDTO> updatePet(@PathVariable Long petId, @RequestBody PetUpdateRequestsDTO requestDto) {
        PetResponseDTO updatedPet = petService.updatePet(petId, requestDto);
        return ResponseEntity.ok(updatedPet);
    }

    // 펫 삭제 (DELETE /api/pets/{petId})
    @DeleteMapping("/{petId}")
    public ResponseEntity<Void> deletePet(@PathVariable Long petId) {
        petService.deletePet(petId);
        return ResponseEntity.noContent().build(); // 내용 없이 204 No Content 응답
    }
}
