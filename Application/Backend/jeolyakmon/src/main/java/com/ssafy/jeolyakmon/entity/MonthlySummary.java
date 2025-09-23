package com.ssafy.jeolyakmon.entity;

import jakarta.persistence.*;
import java.time.LocalDateTime;
import lombok.*;
import org.hibernate.annotations.CreationTimestamp;

import java.math.BigDecimal;
import java.time.Instant;
import java.time.LocalDate;

@Entity
@Table(
        name = "monthly_summary",
        uniqueConstraints = {
                @UniqueConstraint(name = "uk_monthly_user_month", columnNames = {"user_id", "month_start"})
        }
)
@Getter @Setter
@Builder
@AllArgsConstructor
@NoArgsConstructor
public class MonthlySummary {

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    private Long id;

    // 해당 월의 첫째날 (예: 2025-09-01)
    @Column(name = "month_start", nullable = false)
    private LocalDate monthStart;

    @Column(name = "total", nullable = false, precision = 14, scale = 2)
    private BigDecimal total;

    @Column(name = "ment", length = 500)
    private String ment;

    @CreationTimestamp
    @Column(name = "created_at", nullable = false)
    private LocalDateTime createdAt;

    @ManyToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "user_id", nullable = false)
    private User user;
}
