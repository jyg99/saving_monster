// DailySpend.java (유니크키로 중복 방지; category_id null 허용 주의)
package com.ssafy.jeolyakmon.entity;

import jakarta.persistence.*;
import java.time.LocalDate;
import java.time.LocalDateTime;
import lombok.Getter;
import lombok.Setter;

@Getter
@Entity
@Table(
        name = "daily_spend",
        uniqueConstraints = {
                @UniqueConstraint(
                        name = "uk_daily_spend_user_date_category",
                        columnNames = {"user_id", "date", "category_id"}
                )
        },
        indexes = {
                @Index(name = "idx_daily_spend_user_date", columnList = "user_id,date"),
                @Index(name = "idx_daily_spend_category", columnList = "category_id")
        }
)
public class DailySpend {

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    private Long id;

    @Column(name = "date", nullable = false)
    private LocalDate date;

    @Column(name = "amount", nullable = false)
    private Long amount;

    @Column(name = "created_at", nullable = false, updatable = false)
    private LocalDateTime createdAt;

    @ManyToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "user_id", nullable = false)
    private User user;

    @ManyToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "category_id")
    private Category category; // 생활-세부 분류 or 상위 분류

    @PrePersist
    void onCreate() {
        if (createdAt == null) createdAt = LocalDateTime.now();
    }
}
