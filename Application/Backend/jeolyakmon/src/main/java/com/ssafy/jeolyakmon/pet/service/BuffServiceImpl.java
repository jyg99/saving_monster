package com.ssafy.jeolyakmon.pet.service;

import com.ssafy.jeolyakmon.entity.Buff;
import com.ssafy.jeolyakmon.pet.dto.PetStatsDTO;
import com.ssafy.jeolyakmon.pet.repository.BuffRepository;
import lombok.RequiredArgsConstructor;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

@Service
@RequiredArgsConstructor
@Transactional(readOnly = true)
public class BuffServiceImpl implements BuffService {
    private final BuffRepository buffRepository;

    @Override
    public PetStatsDTO getPetBuffs(Long petId) {
        // petId를 사용하여 Buffs 엔티티를 찾습니다.
        Buff buffs = buffRepository.findByPetId(petId)
                .orElseThrow(() -> new IllegalArgumentException("해당 펫의 버프 정보를 찾을 수 없습니다. petId=" + petId));
        // Buffs 엔티티를 PetStatsDto로 변환하여 반환합니다.
        return PetStatsDTO.from(buffs);
    }

    @Override
    @Transactional // 쓰기 작업이므로 트랜잭션 전파
    public PetStatsDTO updatePetBuffs(Long petId, PetStatsDTO requestDto) {
        // petId를 사용하여 Buffs 엔티티를 찾습니다.
        Buff buffs = buffRepository.findByPetId(petId)
                .orElseThrow(() -> new IllegalArgumentException("해당 펫의 버프 정보를 찾을 수 없습니다. petId=" + petId));

        // 엔티티의 비즈니스 메서드를 호출하여 버프 정보를 업데이트합니다.
        buffs.updateBuffs(
                requestDto.getHp(),
                requestDto.getAtk(),
                requestDto.getDef(),
                requestDto.getSpd(),
                requestDto.getCrit()
        );

        // 변경 감지(Dirty Checking)에 의해 트랜잭션이 종료될 때 DB에 자동 반영됩니다.
        // 업데이트된 엔티티를 DTO로 변환하여 반환합니다.
        return PetStatsDTO.from(buffs);
    }
}
