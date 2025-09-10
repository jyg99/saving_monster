package com.ssafy.jeolyakmon.pet.repository;

import com.ssafy.jeolyakmon.entity.PetStat;
import org.springframework.data.jpa.repository.JpaRepository;
import java.util.Optional;
public interface PetStatsRepository extends JpaRepository<PetStat, Long> {
    // Pet ID로 PetStats를 찾는 쿼리 메서드
    Optional<PetStat> findByPets_Id(Long petId);
}
