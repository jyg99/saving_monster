package com.ssafy.jeolyakmon.pet.service;


import com.ssafy.jeolyakmon.entity.Pet;
import com.ssafy.jeolyakmon.pet.dto.PetCreateRequestsDTO;
import com.ssafy.jeolyakmon.pet.dto.PetResponseDTO;
import com.ssafy.jeolyakmon.pet.dto.PetUpdateRequestsDTO;
import com.ssafy.jeolyakmon.pet.repository.PetRepository;
import lombok.Builder;
import lombok.RequiredArgsConstructor;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.util.List;
import java.util.stream.Collectors;

@Service
@RequiredArgsConstructor // final 필드에 대한 생성자 자동 주입
@Transactional(readOnly = true) // 기본적으로 읽기 전용 트랜잭션 설정
public class PetServiceImpl implements PetService {
    private final PetRepository petRepository;

    @Override
    @Transactional // 쓰기 작업이므로 별도 트랜잭션 설정
    public PetResponseDTO createPet(PetCreateRequestsDTO requestDto) {
        // DTO를 Entity로 변환 (실제로는 MapStruct, ModelMapper 등 사용 권장)
        Pet newPet = Pet.builder()
                .userId(requestDto.getUserId())
                .name(requestDto.getName())
                .species(requestDto.getSpecies())
                .stage(1) // 초기 스테이지 설정
                .aurasVisualTier(1) // 초기 티어 설정
                .build();

        Pet savedPet = petRepository.save(newPet);
        // 생성 시 PetStats, Buffs도 함께 초기화하는 로직 추가 가능

        return PetResponseDTO.from(savedPet);
    }

    @Override
    public PetResponseDTO findPetById(Long petId) {
        Pet pet = petRepository.findById(petId)
                .orElseThrow(() -> new IllegalArgumentException("해당 펫을 찾을 수 없습니다. id=" + petId));
        return PetResponseDTO.from(pet);
    }

    @Override
    public List<PetResponseDTO> findPetsByUserId(Long userId) {
        return petRepository.findByUserId(userId).stream()
                .map(PetResponseDTO::from)
                .collect(Collectors.toList());
    }

    @Override
    @Transactional
    public PetResponseDTO updatePet(Long petId, PetUpdateRequestsDTO requestDto) {
        Pet pet = petRepository.findById(petId)
                .orElseThrow(() -> new IllegalArgumentException("해당 펫을 찾을 수 없습니다. id=" + petId));

        // setter 보다는 의미있는 메서드를 엔티티에 만드는 것을 추천 (예: pet.updateInfo(...))
        pet.setName(requestDto.getName());
        pet.setSpecies(requestDto.getSpecies());
        pet.setStage(requestDto.getStage());
        pet.setAurasVisualTier(requestDto.getAurasVisualTier());

        return PetResponseDTO.from(pet); // 변경 감지(Dirty Checking)로 자동 업데이트
    }

    @Override
    @Transactional
    public void deletePet(Long petId) {
        // 펫이 존재하는지 확인 후 삭제
        if (!petRepository.existsById(petId)) {
            throw new IllegalArgumentException("해당 펫을 찾을 수 없습니다. id=" + petId);
        }
        petRepository.deleteById(petId);
    }

}
