package com.ssafy.jeolyakmon.card.repository;

import com.ssafy.jeolyakmon.entity.Budget;
import java.util.List;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;

import java.math.BigDecimal;
import java.time.LocalDate;
import java.util.Optional;

public interface BudgetRepository extends JpaRepository<Budget, Long> {
    Budget findByUserIdAndMonth(Long userId, LocalDate month);

    @Query("""
        select b.monthlyBudget
        from Budget b
        where b.userId = :userId and b.month = :month
    """)
    Optional<BigDecimal> findMonthlyBudget(
            @Param("userId") Long userId,
            @Param("month") LocalDate month
    );

    @Query("""
        select b 
        from Budget b
        where b.userId = :userId and b.month in :months
        """)
    List<Budget> findAllByUserIdAndMonthIn(@Param("userId") Long userId,
            @Param("months") List<LocalDate> months);
}
