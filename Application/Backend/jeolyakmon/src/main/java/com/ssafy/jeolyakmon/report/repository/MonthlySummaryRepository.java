package com.ssafy.jeolyakmon.report.repository;

import com.ssafy.jeolyakmon.entity.MonthlySummary;
import java.time.LocalDate;
import java.util.List;
import java.util.Optional;
import org.springframework.data.jpa.repository.JpaRepository;

public interface MonthlySummaryRepository extends JpaRepository<MonthlySummary, Long> {
    Optional<MonthlySummary> findByUser_IdAndMonthStart(Long userId, LocalDate monthStart);
    List<MonthlySummary> findByUser_IdAndMonthStartBetweenOrderByMonthStartAsc(
            Long userId, LocalDate startInclusive, LocalDate endInclusive
    );

}

