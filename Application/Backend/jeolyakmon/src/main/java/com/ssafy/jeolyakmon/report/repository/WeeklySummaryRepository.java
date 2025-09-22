package com.ssafy.jeolyakmon.report.repository;

import com.ssafy.jeolyakmon.entity.WeeklySummary;
import java.time.LocalDate;
import java.util.List;
import java.util.Optional;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;

public interface WeeklySummaryRepository extends JpaRepository<WeeklySummary, Long> {
    Optional<WeeklySummary> findByUser_IdAndWeekStart(Long userId, LocalDate weekStart);
    boolean existsByUserIdAndWeekStart(Long userId, LocalDate weekStart);
    List<WeeklySummary> findByUser_IdAndWeekStartBetween(Long userId, LocalDate start, LocalDate end);

    // 존재 여부 (연관경로 user.id 사용)
    boolean existsByUser_IdAndWeekStart(Long userId, LocalDate weekStart);

    @Query("""
        select ws
        from WeeklySummary ws
        where ws.user.id = :userId
          and YEAR(ws.weekStart) = :year
          and MONTH(ws.weekStart) = :month
        order by ws.weekStart asc
    """)
    List<WeeklySummary> findAllByUserAndWeekStartInYearMonth(@Param("userId") Long userId,
                                                             @Param("year") int year,
                                                             @Param("month") int month);
}
