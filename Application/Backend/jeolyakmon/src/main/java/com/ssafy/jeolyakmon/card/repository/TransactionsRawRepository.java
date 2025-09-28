package com.ssafy.jeolyakmon.card.repository;

import com.ssafy.jeolyakmon.card.dto.Response.DailySpendDto;
import com.ssafy.jeolyakmon.card.dto.Response.DaySpendDto;
import com.ssafy.jeolyakmon.entity.TransactionsRaw;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;

import java.util.*;
import java.time.LocalDate;

public interface TransactionsRawRepository extends JpaRepository<TransactionsRaw, Long> {

    List<TransactionsRaw> findByUserIdAndSpendDate(Long userId, LocalDate spendDate);


    List<TransactionsRaw> findByUserIdAndSpendDateBetween(
            Long userId, LocalDate startDate, LocalDate endDate
    );

    @Query("""
  select new com.ssafy.jeolyakmon.card.dto.Response.DailySpendDto(
      t.spendDate, t.catType, t.amount
  )
  from TransactionsRaw t
  where t.userId = :userId
    and t.spendDate between :start and :end
  order by t.spendDate asc, t.id asc
    """)
    List<DailySpendDto> findDailyRowsByDate(@Param("userId") Long userId,
                                            @Param("start") LocalDate start,
                                            @Param("end") LocalDate end);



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

    @Query("select t.transId from TransactionsRaw t where t.transId in :ids")
    Set<String> findExistingTransIds(@Param("ids") Collection<String> ids);

    @Query("select t.transId from TransactionsRaw t " +
            "where t.userId = :userId and t.transId in :ids")
    Set<String> findExistingTransIdsByUser(@Param("userId") Long userId, @Param("ids") Set<String> ids);


}
