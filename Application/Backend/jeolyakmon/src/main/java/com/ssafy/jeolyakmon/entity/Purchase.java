package com.ssafy.jeolyakmon.entity;

import jakarta.persistence.*;
import java.time.Instant;
import java.time.LocalDateTime;

import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

@Getter
@Setter
@Entity
@NoArgsConstructor
@Table(name = "purchases")
public class Purchase {

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    @Column(name = "id", nullable = false)
    private Long id;

    @Column(name = "qty", nullable = false)
    private Integer qty;

    @Column(name = "created_at", nullable = false)
    private LocalDateTime createdAt;

    // userId2 필드를 User 엔티티와의 연관 관계로 변경
    @ManyToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "user_id", nullable = false) // DB에는 'user_id' 컬럼으로 생성됨
    private User user;

    @Column(name = "item_id")
    private Long itemId;

    // 생성자도 관계에 맞게 수정
    public Purchase(User user, Long itemId, Integer qty) {
        this.user = user;
        this.itemId = itemId;
        this.qty = qty;
        this.createdAt = LocalDateTime.now();
    }
}
