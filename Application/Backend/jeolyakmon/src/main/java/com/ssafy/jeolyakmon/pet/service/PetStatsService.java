package com.ssafy.jeolyakmon.pet.service;

import com.ssafy.jeolyakmon.pet.dto.StatsCreateRequestDTO;
import com.ssafy.jeolyakmon.pet.dto.StatsResponseDTO;
import com.ssafy.jeolyakmon.pet.dto.StatsUpdateRequestDTO;

public interface PetStatsService {
    StatsResponseDTO getPetStats(String publicId, Long petId);
    StatsResponseDTO updatePetStats(String publicId, Long petId, StatsUpdateRequestDTO requestDto);
    StatsResponseDTO createPetStats(String publicId, Long petId);
}
