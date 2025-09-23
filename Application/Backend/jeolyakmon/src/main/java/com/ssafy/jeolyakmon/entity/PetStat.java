package com.ssafy.jeolyakmon.entity;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.FetchType;
import jakarta.persistence.Id;
import jakarta.persistence.JoinColumn;
import jakarta.persistence.MapsId;
import jakarta.persistence.OneToOne;
import jakarta.persistence.Table;
import java.time.Instant;
import java.time.LocalDateTime;

import lombok.*;

@Getter
@Setter
@Builder
@NoArgsConstructor // JPA를 위한 기본 생성자
@AllArgsConstructor // @Builder를 위한 모든 필드를 받는 생성자
@Entity
@Table(name = "pet_stats")
public class PetStat {

    @Id
    @Column(name = "pet_id", nullable = false)
    private Long id;

    @MapsId
    @OneToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "pet_id", nullable = false)
    private Pet pets;

    @Column(name = "hp", nullable = false)
    private Integer hp;

    @Column(name = "atk", nullable = false)
    private Integer atk;

    @Column(name = "def", nullable = false)
    private Integer def;

    @Column(name = "spd", nullable = false)
    private Integer spd;

    @Column(name = "crit", nullable = false)
    private Integer crit;

    @Column(name = "updated_at", nullable = false)
    private LocalDateTime updatedAt;


    public void updateStats(int hp, int atk, int def, int spd, int crit) {
        this.hp = hp;
        this.atk = atk;
        this.def = def;
        this.spd = spd;
        this.crit = crit;
    }
}