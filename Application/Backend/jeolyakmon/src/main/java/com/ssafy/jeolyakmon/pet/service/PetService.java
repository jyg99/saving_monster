package com.ssafy.jeolyakmon.pet.service;
import com.ssafy.jeolyakmon.pet.dto.PetCreateRequestsDTO;
import com.ssafy.jeolyakmon.pet.dto.PetResponseDTO;
import com.ssafy.jeolyakmon.pet.dto.PetUpdateRequestsDTO;

import java.util.List;


public interface PetService {
    PetResponseDTO createPet(String publicId, PetCreateRequestsDTO requestDto);

    List<PetResponseDTO> findPetsByPublicId(String publicId);

    PetResponseDTO findPetByPublicIdAndPetId(String publicId, Long petId);

    PetResponseDTO updatePet(String publicId, Long petId, PetUpdateRequestsDTO requestDto);

    void deletePet(String publicId, Long petId);

}
