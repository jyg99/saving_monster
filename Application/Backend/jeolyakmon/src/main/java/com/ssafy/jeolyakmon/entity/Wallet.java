package com.ssafy.jeolyakmon.entity;

import jakarta.persistence.*;

import java.time.Instant;
import java.time.LocalDateTime;

import lombok.Getter;
import lombok.Setter;
import org.hibernate.annotations.CreationTimestamp;

@Getter
@Setter
@Entity
@Table(name = "wallets")
public class Wallet {

    @Id // 이 필드가 PK입니다.
    @Column(name = "user_id") // DB 컬럼 이름은 user_id 입니다.
    private Long id; // DB가 아닌 User 객체로부터 ID를 받아올 것입니다.

    @OneToOne(fetch = FetchType.LAZY)
    @MapsId // users 필드의 ID를 위의 @Id 필드에 매핑합니다.
    @JoinColumn(name = "user_id") // DB에 생성될 FK 컬럼 이름입니다.
    private User users;

    @Column(name = "game_cash", nullable = false)
    private Long gameCash;

    @Column(name = "crystal", nullable = false)
    private Long crystal;

    @CreationTimestamp
    @Column(name = "updated_at", nullable = false)
    private LocalDateTime updatedAt;

    /**
     * 지갑의 재화(gameCash)를 차감합니다.
     * @param amount 차감할 금액
     */
    public void decreaseCash(Long amount) {
        if (this.gameCash < amount) {
            throw new RuntimeException("잔액이 부족합니다."); // 방어적 코드로, 서비스 로직에서 이미 검증했더라도 한번 더 확인
        }
        this.gameCash -= amount;
    }

    public void increaseGameCash(Long amount) {
        if (amount <= 0) {
            throw new IllegalArgumentException("증가량은 0보다 커야 합니다.");
        }
        this.gameCash += amount;
    }

    public void increaseCrystal(Long amount) {
        if (amount <= 0) {
            throw new IllegalArgumentException("증가량은 0보다 커야 합니다.");
        }
        this.crystal += amount;
    }

    public void decreaseCrystal(Long amount) {
        if (amount <= 0) {
            throw new IllegalArgumentException("감소량은 0보다 커야 합니다.");
        }
        if (this.crystal < amount) {
            throw new RuntimeException("크리스탈 잔액이 부족합니다.");
        }
        this.crystal -= amount;
    }
}