package com.ssafy.jeolyakmon.pet.service;


import com.ssafy.jeolyakmon.common.repository.UserRepository;
import com.ssafy.jeolyakmon.entity.Pet;
import com.ssafy.jeolyakmon.entity.User;
import com.ssafy.jeolyakmon.pet.dto.PetCreateRequestsDTO;
import com.ssafy.jeolyakmon.pet.dto.PetResponseDTO;
import com.ssafy.jeolyakmon.pet.dto.PetUpdateRequestsDTO;
import com.ssafy.jeolyakmon.pet.exception.ResourceNotFoundException;
import com.ssafy.jeolyakmon.pet.repository.PetRepository;
import lombok.RequiredArgsConstructor;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.util.List;
import java.util.stream.Collectors;

@Service
@Transactional(readOnly = true) // 기본적으로 읽기 전용 트랜잭션 설정

public class PetServiceImpl implements PetService {

    private final UserRepository userRepository; // User 엔티티를 조회하기 위해 필요
    private final PetRepository petRepository;
    private final PetStatsService petStatsService; // PetStatsService 의존성 주입
    private final PetBuffService petBuffService;   // PetBuffService 의존성 주입

    // 생성자를 통해 의존성 주입
    public PetServiceImpl(UserRepository userRepository, PetRepository petRepository,
                          PetStatsService petStatsService,
                          PetBuffService petBuffService) {
        this.userRepository = userRepository;
        this.petRepository = petRepository;
        this.petStatsService = petStatsService;
        this.petBuffService = petBuffService;
    }

    @Override
    @Transactional
    public PetResponseDTO createPet(String publicId, PetCreateRequestsDTO requestDto) {
        // 1. 사용자 존재 여부 확인
        User user = userRepository.findByPublicId(publicId)
                .orElseThrow(() -> new ResourceNotFoundException("User not found with uuid: " + publicId));

        // 2. DTO를 Pet 엔티티로 변환
        Pet pet = Pet.builder()
                .name(requestDto.getName())
                .species(requestDto.getSpecies())
                .userId(user.getId()) // 관계 설정
                .aurasVisualTier(0)
                .stage(0)
                .build();

        // 3. 펫 저장
        Pet savedPet = petRepository.save(pet);
        petStatsService.createPetStats(publicId, savedPet.getId());
        petBuffService.createPetBuff(publicId, savedPet.getId());
        // 4. 저장된 엔티티를 DTO로 변환하여 반환
        return PetResponseDTO.from(savedPet);
    }



    @Override
    @Transactional(readOnly = true) // 데이터 변경이 없는 조회 연산이므로 readOnly=true 설정
    public List<PetResponseDTO> findPetsByPublicId(String publicId) {
        // 사용자 존재 여부를 먼저 확인하는 것이 더 안전합니다.
        if (!userRepository.existsByPublicId(publicId)) {
            throw new ResourceNotFoundException("User not found with id: " + publicId);
        }

        return petRepository.findByUserPublicId(publicId).stream()
                .map(PetResponseDTO::from)
                .collect(Collectors.toList());
    }

    @Override
    @Transactional(readOnly = true)
    public PetResponseDTO findPetByPublicIdAndPetId(String publicId, Long petId) {
        // petId와 PublicId로 펫을 조회하여 소유권을 동시에 검증
        Pet pet = petRepository.findByPetIdAndUserPublicId(petId, publicId)
                .orElseThrow(() -> new ResourceNotFoundException("Pet not found with id " + petId + " for user " + publicId));

        return PetResponseDTO.from(pet);
    }

    @Override
    @Transactional
    public PetResponseDTO updatePet(String publicId, Long petId, PetUpdateRequestsDTO requestDto) {
        // 1. 펫 조회 및 소유권 검증
        Pet pet = petRepository.findByPetIdAndUserPublicId(petId, publicId)
                .orElseThrow(() -> new ResourceNotFoundException("Pet not found with id " + petId + " for user " + publicId));

        // 2. 펫 정보 업데이트 (변경 감지 - Dirty Checking 활용)
        pet.updatePetInfo(requestDto.getName(), requestDto.getSpecies(),requestDto.getStage(),requestDto.getAurasVisualTier());
        // petRepository.save(pet)을 명시적으로 호출할 필요 없음 (트랜잭션 종료 시 자동 반영)

        return PetResponseDTO.from(pet);
    }

    @Override
    @Transactional
    public void deletePet(String publicId, Long petId) {
        // 1. 펫 조회 및 소유권 검증
        Pet pet = petRepository.findByPetIdAndUserPublicId(petId, publicId)
                .orElseThrow(() -> new ResourceNotFoundException("Pet not found with id " + petId + " for user " + publicId));

        // 2. 펫 삭제
        petRepository.delete(pet);
    }


}
