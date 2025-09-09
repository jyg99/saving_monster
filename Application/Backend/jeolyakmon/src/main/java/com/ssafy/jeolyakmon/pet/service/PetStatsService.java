package com.ssafy.jeolyakmon.pet.service;

import com.ssafy.jeolyakmon.pet.dto.StatsResponseDTO;
import com.ssafy.jeolyakmon.pet.dto.StatsUpdateRequestDTO;

public interface PetStatsService {
    StatsResponseDTO getPetStats(Long petId);
    StatsResponseDTO updatePetStats(Long petId, StatsUpdateRequestDTO requestDto);
}
