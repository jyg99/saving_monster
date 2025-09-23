package com.ssafy.jeolyakmon.report.repository;

import com.ssafy.jeolyakmon.card.dto.Response.TipsDto;
import com.ssafy.jeolyakmon.entity.DailyAdvice;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;
import java.util.*;
import java.time.LocalDate;

public interface DailyAdviceRepository extends JpaRepository<DailyAdvice, Long> {
    boolean existsByInputsHash(String inputsHash);

    @Query("""
        select new com.ssafy.jeolyakmon.card.dto.Response.TipsDto(
            d.reportDate, d.text
        )
        from DailyAdvice d
        where d.user.id = :userId
          and d.reportDate between :start and :end
        order by d.reportDate asc
    """)
    List<TipsDto> findWeekAdvice(@Param("userId") Long userId,
                                 @Param("start") LocalDate start,
                                 @Param("end") LocalDate end);

    List<DailyAdvice> findByUser_IdAndReportDate(Long userId, LocalDate reportDate);
}
