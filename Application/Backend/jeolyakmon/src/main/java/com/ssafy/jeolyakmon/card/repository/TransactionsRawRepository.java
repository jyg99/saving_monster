package com.ssafy.jeolyakmon.card.repository;

import com.ssafy.jeolyakmon.entity.TransactionsRaw;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;

import java.util.*;
import java.time.LocalDate;

public interface TransactionsRawRepository extends JpaRepository<TransactionsRaw, Long> {
    List<TransactionsRaw> findByUserIdAndSpendDateAndTransactionType(Long userId, LocalDate spendDate, String transactionType);

    List<TransactionsRaw> findByUserIdAndSpendDateBetweenAndTransactionType(
            Long userId, LocalDate startDate, LocalDate endDate, String transactionType
    );

    @Query(value = """
        SELECT COALESCE(SUM(t.amount), 0)
        FROM transactions_raw t
        WHERE t.user_id = :userId
          AND t.transaction_type = :type
          AND t.spend_date BETWEEN :start AND :end
    """, nativeQuery = true)
    Long sumAmountByUserAndTypeAndDateBetween(
            @Param("userId") Long userId,
            @Param("type") String transactionType,
            @Param("start") LocalDate start,
            @Param("end") LocalDate end
    );


    @Query(value = """
        SELECT COALESCE(SUM(t.amount), 0)
        FROM transactions_raw t
        WHERE t.user_id = :userId
          AND t.spend_date BETWEEN :start AND :end
    """, nativeQuery = true)
    Long sumAmountByUserAndDateBetween(
            @Param("userId") Long userId,
            @Param("start") LocalDate start,
            @Param("end") LocalDate end
    );

}
