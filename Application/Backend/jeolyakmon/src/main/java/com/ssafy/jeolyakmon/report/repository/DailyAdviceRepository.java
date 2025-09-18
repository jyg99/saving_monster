package com.ssafy.jeolyakmon.report.repository;

import com.ssafy.jeolyakmon.entity.DailyAdvice;
import org.springframework.data.jpa.repository.JpaRepository;

public interface DailyAdviceRepository extends JpaRepository<DailyAdvice, Long> {
    boolean existsByInputsHash(String inputsHash);
}
