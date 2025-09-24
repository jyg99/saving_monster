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

    



    List<TransactionsRaw> findByUserIdAndSpendDateAndTransactionType(Long userId, LocalDate spendDate, String transactionType);

    List<TransactionsRaw> findByUserIdAndCardIdInAndSpendDateBetweenAndTransactionTypeOrderBySpendDateDescSpendTimeDesc(
            Long userId,
            List<String> cardNos,
            LocalDate start,
            LocalDate end,
            String transactionType
    );

    List<TransactionsRaw> findByUserIdAndSpendDateBetweenAndTransactionType(
            Long userId, LocalDate startDate, LocalDate endDate, String transactionType
    );

    @Query("""
          select new com.ssafy.jeolyakmon.card.dto.Response.DaySpendDto(
              t.spendDate, t.catType, sum(t.amount)
          )
          from TransactionsRaw t
          where t.userId = :userId
            and t.transactionType = '1'
            and t.spendDate between :start and :end
          group by t.spendDate, t.catType
          order by t.spendDate asc, t.catType asc
        """)
    List<DaySpendDto> findDailySpendAggregated(@Param("userId") Long userId,
                                               @Param("start") LocalDate start,
                                               @Param("end") LocalDate end);





    @Query("""
  select new com.ssafy.jeolyakmon.card.dto.Response.DailySpendDto(
      t.spendDate, t.catType, t.amount
  )
  from TransactionsRaw t
  where t.userId = :userId
    and t.transactionType = :type
    and t.spendDate between :start and :end
  order by t.spendDate asc, t.id asc
    """)
    List<DailySpendDto> findDailyRowsByDate(@Param("userId") Long userId,
                                            @Param("type") String type,
                                            @Param("start") LocalDate start,
                                            @Param("end") LocalDate end);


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


    @Query(value = """
    select coalesce(sum(t.amount), 0)
    from transactions_raw t
    where t.user_id = :userId
      and t.transaction_type = '1'
      and t.spend_date between :start and :end
""", nativeQuery=true)
    Long sumType1ByUserAndDateBetween(@Param("userId") Long userId,
                                      @Param("start") LocalDate start,
                                      @Param("end") LocalDate end);

    @Query("select t.transId from TransactionsRaw t where t.transId in :ids")
    Set<String> findExistingTransIds(@Param("ids") Collection<String> ids);

}
