package com.ssafy.jeolyakmon.entity;

import jakarta.persistence.*;

import java.time.Instant;

import lombok.*;
import org.springframework.data.annotation.CreatedDate;
import org.springframework.data.jpa.domain.support.AuditingEntityListener;

@Getter
@Setter
@Entity
@EntityListeners(AuditingEntityListener.class)
@NoArgsConstructor(access = AccessLevel.PROTECTED)
@Table(name = "pets")
public class Pet {

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    @Column(name = "id", nullable = false)
    private Long id;

    @Column(name = "user_id", nullable = false)
    private Long userId;

    @Column(name = "name", nullable = false, length = 50)
    private String name;

    @Column(name = "species", length = 50)
    private String species;

    @Column(name = "stage", nullable = false)
    private Integer stage;

    @Column(name = "auras_visual_tier", nullable = false)
    private Integer aurasVisualTier;

    @CreatedDate
    @Column(name = "created_at", nullable = false)
    private Instant createdAt;

    @Builder
    public Pet(Long userId, String name, String species, Integer stage, Integer aurasVisualTier) {
        this.userId = userId;
        this.name = name;
        this.species = species;
        this.stage = stage;
        this.aurasVisualTier = aurasVisualTier;
    }

    /**
     * 펫의 정보를 수정하는 비즈니스 로직.
     * 이 메서드를 통해 엔티티의 상태 변경을 한 곳에서 관리할 수 있습니다.
     * @param name 새로운 이름
     * @param species 새로운 종
     * @param stage 진화 단계
     * @param aurasVisualTier 아우라 티어
     */
    public void updatePetInfo(String name, String species, Integer stage, Integer aurasVisualTier) {
        if (name != null && !name.isBlank()) {
            this.name = name;
        }
        if (species != null && !species.isBlank()) {
            this.species = species;
        }
        if(stage != null){
            this.stage = stage;
        }
        if(aurasVisualTier != null){
            this.aurasVisualTier = aurasVisualTier;
        }

    }

}