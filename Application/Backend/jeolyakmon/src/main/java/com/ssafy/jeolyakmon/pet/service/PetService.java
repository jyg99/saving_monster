package com.ssafy.jeolyakmon.pet.service;
import com.ssafy.jeolyakmon.pet.dto.PetCreateRequestsDTO;
import com.ssafy.jeolyakmon.pet.dto.PetResponseDTO;
import com.ssafy.jeolyakmon.pet.dto.PetUpdateRequestsDTO;

import java.util.List;


public interface PetService {
    /**
     * 새로운 펫 생성
     */
    PetResponseDTO createPet(PetCreateRequestsDTO requestDto);

    /**
     * ID로 펫 정보 조회
     */
    PetResponseDTO findPetById(Long petId);

    /**
     * 특정 사용자의 모든 펫 목록 조회
     */
    List<PetResponseDTO> findPetsByUserId(Long userId);

    /**
     * 펫 정보 수정
     */
    PetResponseDTO updatePet(Long petId, PetUpdateRequestsDTO requestDto);

    /**
     * 펫 삭제
     */
    void deletePet(Long petId);
}
