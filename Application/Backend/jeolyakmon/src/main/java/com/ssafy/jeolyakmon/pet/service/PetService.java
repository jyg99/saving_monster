package com.ssafy.jeolyakmon.pet.service;
import com.ssafy.jeolyakmon.pet.dto.PetCreateRequestsDTO;
import com.ssafy.jeolyakmon.pet.dto.PetResponseDTO;
import com.ssafy.jeolyakmon.pet.dto.PetUpdateRequestsDTO;

import java.util.List;


public interface PetService {
    PetResponseDTO createPet(Long userId, PetCreateRequestsDTO requestDto);

    List<PetResponseDTO> findPetsByUserId(Long userId);

    PetResponseDTO findPetByUserIdAndPetId(Long userId, Long petId);

    PetResponseDTO updatePet(Long userId, Long petId, PetUpdateRequestsDTO requestDto);

    void deletePet(Long userId, Long petId);

}
