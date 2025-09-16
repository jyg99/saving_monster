package com.ssafy.jeolyakmon.pet.service;

import com.ssafy.jeolyakmon.pet.dto.StatsCreateRequestDTO;
import com.ssafy.jeolyakmon.pet.dto.StatsResponseDTO;
import com.ssafy.jeolyakmon.pet.dto.StatsUpdateRequestDTO;

public interface PetStatsService {
    StatsResponseDTO getPetStats(Long userId, Long petId);
    StatsResponseDTO updatePetStats(Long userId, Long petId, StatsUpdateRequestDTO requestDto);
    StatsResponseDTO createPetStats(Long userId, Long petId);
}
