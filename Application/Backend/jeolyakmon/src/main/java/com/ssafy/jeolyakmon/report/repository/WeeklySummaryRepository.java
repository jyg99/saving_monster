package com.ssafy.jeolyakmon.report.repository;

import com.ssafy.jeolyakmon.entity.WeeklySummary;
import java.time.LocalDate;
import java.util.List;
import java.util.Optional;
import org.springframework.data.jpa.repository.JpaRepository;

public interface WeeklySummaryRepository extends JpaRepository<WeeklySummary, Long> {
    Optional<WeeklySummary> findByUser_IdAndWeekStart(Long userId, LocalDate weekStart);
    boolean existsByUserIdAndWeekStart(Long userId, LocalDate weekStart);
    List<WeeklySummary> findByUser_IdAndWeekStartBetween(Long userId, LocalDate start, LocalDate end);


}
