package com.ssafy.jeolyakmon.report.repository;

import com.ssafy.jeolyakmon.entity.WeeklyCategorySummary;
import com.ssafy.jeolyakmon.entity.WeeklySummary;
import java.util.List;
import org.springframework.data.jpa.repository.EntityGraph;
import org.springframework.data.jpa.repository.JpaRepository;

public interface WeeklyCategorySummaryRepository extends JpaRepository<WeeklyCategorySummary, Long> {
    @EntityGraph(attributePaths = "category")
    List<WeeklyCategorySummary> findByWeeklySummary(WeeklySummary weeklySummary);
    List<WeeklyCategorySummary> findAllByWeeklySummaryIn(List<WeeklySummary> weeks);
    void deleteByWeeklySummary(WeeklySummary weeklySummary);
}