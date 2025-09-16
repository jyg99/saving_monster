package com.ssafy.jeolyakmon.card.repository;

import com.ssafy.jeolyakmon.entity.TransactionsRaw;
import org.springframework.data.jpa.repository.JpaRepository;
import java.util.*;
import java.time.LocalDate;

public interface TransactionsRawRepository extends JpaRepository<TransactionsRaw, Long> {
    List<TransactionsRaw> findByUserIdAndSpendDate(Long userId, LocalDate spendDate);
}
