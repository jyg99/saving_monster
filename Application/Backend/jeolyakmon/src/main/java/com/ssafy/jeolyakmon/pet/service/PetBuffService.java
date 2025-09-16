package com.ssafy.jeolyakmon.pet.service;

import com.ssafy.jeolyakmon.pet.dto.BuffCreateRequestDTO;
import com.ssafy.jeolyakmon.pet.dto.BuffResponseDTO;
import com.ssafy.jeolyakmon.pet.dto.BuffUpdateRequestDTO;

public interface PetBuffService {
    BuffResponseDTO createPetBuff(String publicId, Long petId);
    BuffResponseDTO getPetBuff(String publicId, Long petId);
    BuffResponseDTO updatePetBuff(String publicId, Long petId, BuffUpdateRequestDTO requestDto);
}
