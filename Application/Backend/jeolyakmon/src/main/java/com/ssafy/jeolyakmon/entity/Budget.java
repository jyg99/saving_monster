package com.ssafy.jeolyakmon.entity;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.Id;
import jakarta.persistence.Table;
import java.math.BigDecimal;
import java.time.LocalDate;
import lombok.Getter;
import lombok.Setter;

@Getter
@Setter
@Entity
@Table(name = "budgets")
public class Budget {

    @Id
    @Column(name = "id", nullable = false)
    private Long id;

    @Column(name = "month", nullable = false)
    private LocalDate month;

    @Column(name = "income_base", nullable = false, precision = 14, scale = 2)
    private BigDecimal incomeBase;

    @Column(name = "rule_percent", nullable = false, precision = 5, scale = 2)
    private BigDecimal rulePercent;

    @Column(name = "monthly_budget", nullable = false, precision = 14, scale = 2)
    private BigDecimal monthlyBudget;

    @Column(name = "user_id", nullable = false)
    private Long userId;

}