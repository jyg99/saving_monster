package com.ssafy.jeolyakmon.pet.repository;

import com.ssafy.jeolyakmon.entity.Buff;
import org.springframework.data.jpa.repository.JpaRepository;

import java.util.Optional;

public interface BuffRepository extends JpaRepository<Buff, Long> {
    // Pet ID로 Buffs를 찾는 쿼리 메서드
    Optional<Buff> findByPetId(Long petId);
}