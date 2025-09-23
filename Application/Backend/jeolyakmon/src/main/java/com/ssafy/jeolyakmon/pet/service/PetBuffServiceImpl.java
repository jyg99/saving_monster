package com.ssafy.jeolyakmon.pet.service;

import com.ssafy.jeolyakmon.entity.Buff;
import com.ssafy.jeolyakmon.entity.Pet;
import com.ssafy.jeolyakmon.pet.dto.BuffCreateRequestDTO;
import com.ssafy.jeolyakmon.pet.dto.BuffResponseDTO;
import com.ssafy.jeolyakmon.pet.dto.BuffUpdateRequestDTO;
import com.ssafy.jeolyakmon.pet.repository.BuffRepository; // (생성 필요)
import com.ssafy.jeolyakmon.pet.repository.PetRepository;
import lombok.RequiredArgsConstructor;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.time.Instant;
import java.time.LocalDateTime;

@Service
@RequiredArgsConstructor
@Transactional(readOnly = true)
public class PetBuffServiceImpl implements PetBuffService {

    private final BuffRepository buffRepository;
    private final PetRepository petRepository;

    @Override
    @Transactional
    public BuffResponseDTO createPetBuff(String publicId, Long petId) {
        Pet pet = petRepository.findById(petId) // petId로 Pet 조회
                .orElseThrow(() -> new IllegalArgumentException("해당 펫을 찾을 수 없습니다."));

        if (buffRepository.existsById(petId)) {
            throw new IllegalStateException("이미 해당 펫의 버프 정보가 존재합니다.");
        }
        if (buffRepository.existsById(petId)) {
            throw new IllegalStateException("이미 해당 펫의 버프 정보가 존재합니다.");
        }

        Buff newBuff = Buff.builder()
                .pets(pet)
                .hp(0)
                .atk(0)
                .def(0)
                .spd(0)
                .crit(0)
                .updatedAt(LocalDateTime.now())
                .build();

        Buff savedBuff = buffRepository.save(newBuff);
        return BuffResponseDTO.from(savedBuff);
    }

    @Override
    public BuffResponseDTO getPetBuff(String publicId, Long petId) {
        if (!petRepository.existsByPetIdAndUserPublicId(petId,publicId)) {
            throw new IllegalArgumentException("해당 펫을 찾을 수 없거나 소유권이 없습니다.");
        }
        Buff buff = buffRepository.findById(petId)
                .orElseThrow(() -> new IllegalArgumentException("해당 펫의 버프 정보를 찾을 수 없습니다."));
        return BuffResponseDTO.from(buff);
    }

    @Override
    @Transactional
    public BuffResponseDTO updatePetBuff(String publicId, Long petId, BuffUpdateRequestDTO requestDto) {
        // 1. 펫의 존재 및 소유권 확인
        if (!petRepository.existsByPetIdAndUserPublicId(petId, publicId)) {
            throw new IllegalArgumentException("해당 펫을 찾을 수 없거나 소유권이 없습니다.");
        }
        Buff buff = buffRepository.findById(petId)
                .orElseThrow(() -> new IllegalArgumentException("해당 펫의 버프 정보를 찾을 수 없습니다."));

        buff.updateBuffs(
                requestDto.getHp(),
                requestDto.getAtk(),
                requestDto.getDef(),
                requestDto.getSpd(),
                requestDto.getCrit()
        );
        // JPA의 변경 감지(Dirty Checking)에 의해 자동 업데이트됨

        return BuffResponseDTO.from(buff);
    }
}
