package com.ssafy.jeolyakmon.pet.repository;

import com.ssafy.jeolyakmon.entity.Buff;
import org.springframework.data.jpa.repository.JpaRepository;

public interface BuffRepository extends JpaRepository<Buff, Long> {
    // 필요한 경우 추가적인 쿼리 메서드 정의
}
