package com.ssafy.jeolyakmon.entity;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.Id;
import jakarta.persistence.Table;
import java.time.Instant;

import lombok.*;

@Getter
@Setter
@Entity
@NoArgsConstructor(access = AccessLevel.PROTECTED)
@Table(name = "pets")
public class Pet {

    @Id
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

}