package com.ssafy.jeolyakmon.report.repository;

import com.ssafy.jeolyakmon.entity.WeeklySummary;
import java.time.LocalDate;
import java.util.Optional;
import org.springframework.data.jpa.repository.JpaRepository;

public interface WeeklySummaryRepository extends JpaRepository<WeeklySummary, Long> {
    Optional<WeeklySummary> findByUserIdAndWeekStart(Long userId, LocalDate weekStart);
    boolean existsByUserIdAndWeekStart(Long userId, LocalDate weekStart);
}
