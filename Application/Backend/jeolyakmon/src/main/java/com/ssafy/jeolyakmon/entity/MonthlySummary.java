package com.ssafy.jeolyakmon.entity;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.Id;
import jakarta.persistence.Table;
import java.math.BigDecimal;
import java.time.Instant;
import java.time.LocalDate;
import lombok.Getter;
import lombok.Setter;

@Getter
@Setter
@Entity
@Table(name = "monthly_summary")
public class MonthlySummary {

    @Id
    @Column(name = "id", nullable = false)
    private Long id;

    @Column(name = "month", nullable = false)
    private LocalDate month;

    @Column(name = "total_income", precision = 14, scale = 2)
    private BigDecimal totalIncome;

    @Column(name = "total_spend", precision = 14, scale = 2)
    private BigDecimal totalSpend;

    @Column(name = "total_saving", precision = 14, scale = 2)
    private BigDecimal totalSaving;

    @Column(name = "amount", nullable = false, precision = 14, scale = 2)
    private BigDecimal amount;

    @Column(name = "created_at", nullable = false)
    private Instant createdAt;

    @Column(name = "user_id", nullable = false)
    private Long userId;

    @Column(name = "category_id")
    private Long categoryId;

}