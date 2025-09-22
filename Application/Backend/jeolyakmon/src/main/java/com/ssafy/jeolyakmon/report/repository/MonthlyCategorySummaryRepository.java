package com.ssafy.jeolyakmon.report.repository;

import com.ssafy.jeolyakmon.entity.MonthlyCategorySummary;
import com.ssafy.jeolyakmon.entity.MonthlySummary;
import io.lettuce.core.dynamic.annotation.Param;
import java.time.LocalDate;
import java.util.List;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;

public interface MonthlyCategorySummaryRepository extends
        JpaRepository<MonthlyCategorySummary, Long> {
    List<MonthlyCategorySummary> findByMonthlySummary(MonthlySummary monthlySummary);
    @Query("""
       select mcs
       from MonthlyCategorySummary mcs
       join fetch mcs.category c
       where mcs.monthlySummary in :summaries
    """)
    List<MonthlyCategorySummary> findAllByMonthlySummaryInWithCategory(
            @Param("summaries") List<MonthlySummary> summaries
    );
    void deleteByMonthlySummary(MonthlySummary ms);
}
