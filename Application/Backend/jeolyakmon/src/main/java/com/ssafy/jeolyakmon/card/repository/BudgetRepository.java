package com.ssafy.jeolyakmon.card.repository;

import com.ssafy.jeolyakmon.entity.Budget;
import org.springframework.data.jpa.repository.JpaRepository;

import java.time.LocalDate;
import java.util.Optional;

public interface BudgetRepository extends JpaRepository<Budget, Long> {
    Budget findByUserIdAndMonth(Long userId, LocalDate month);
}
