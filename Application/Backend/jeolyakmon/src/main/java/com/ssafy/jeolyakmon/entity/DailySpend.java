// DailySpend.java (유니크키로 중복 방지; category_id null 허용 주의)
package com.ssafy.jeolyakmon.entity;

import jakarta.persistence.*;
import java.time.LocalDate;
import java.time.LocalDateTime;
import lombok.AccessLevel;
import lombok.AllArgsConstructor;
import lombok.Builder;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;
import org.hibernate.annotations.CreationTimestamp;

@Getter
@Entity
@Builder
@AllArgsConstructor
@NoArgsConstructor(access = AccessLevel.PROTECTED)
@Table(
        name = "daily_spend",
        uniqueConstraints = {
                @UniqueConstraint(
                        name = "uk_daily_spend_user_date",
                        columnNames = {"user_id", "date"}
                )
        },
        indexes = {
                @Index(name = "idx_daily_spend_user_date", columnList = "user_id,date"),
        }
)
public class DailySpend {

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    private Long id;

    @Column(name = "date", nullable = false)
    private LocalDate date;

    @Setter
    @Column(name = "amount", nullable = false)
    private Long amount;

    @CreationTimestamp
    @Column(name = "created_at", nullable = false, updatable = false)
    private LocalDateTime createdAt;

    @ManyToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "user_id", nullable = false)
    private User user;

    @Setter
    @Column(name = "received", nullable = false)
    private boolean received = false;


}
