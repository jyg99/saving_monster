package com.ssafy.jeolyakmon.pet.service;

import com.ssafy.jeolyakmon.pet.dto.PetStatsDTO;

public interface BuffService {
    /**
     * petId로 펫의 버프 정보를 조회합니다.
     *
     * @param petId 조회할 펫의 ID
     * @return 펫의 버프 정보를 담은 DTO
     */
    PetStatsDTO getPetBuffs(Long petId);

    /**
     * petId에 해당하는 펫의 버프 정보를 수정합니다.
     *
     * @param petId      수정할 펫의 ID
     * @param requestDto 수정할 버프 정보를 담은 DTO
     * @return 수정된 버프 정보를 담은 DTO
     */
    PetStatsDTO updatePetBuffs(Long petId, PetStatsDTO requestDto);
}
