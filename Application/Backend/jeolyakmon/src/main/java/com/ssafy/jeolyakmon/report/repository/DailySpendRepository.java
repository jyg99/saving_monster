package com.ssafy.jeolyakmon.report.repository;

import com.ssafy.jeolyakmon.entity.DailySpend;
import java.time.LocalDate;
import java.util.List;
import java.util.Optional;
import org.springframework.data.jpa.repository.JpaRepository;

public interface DailySpendRepository extends JpaRepository<DailySpend, Integer> {
    Optional<DailySpend> findByUser_IdAndDate(Long userId, LocalDate date);

    boolean existsByUser_IdAndDate(Long userId, LocalDate date);

    List<DailySpend> findAllByUser_IdOrderByDateAsc(Long userId);
    List<DailySpend> findAllByIdInAndUser_IdAndReceivedFalse(List<Long> ids, Long userId);
    List<DailySpend> findAllByUser_IdAndReceivedFalseOrderByDateAsc(Long userId);
}
