package com.ssafy.jeolyakmon.entity;

import jakarta.persistence.*;

import java.time.Instant;
import java.time.LocalDateTime;

import lombok.*;

@Getter
@Setter
@Entity
@Builder
@NoArgsConstructor
@AllArgsConstructor
@Table(name = "gifticon_providers")
public class GifticonProvider {

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    private Long id;

    @Column(name = "name", nullable = false, length = 100)
    private String name;

    @Column(name = "created_at", nullable = false)
    private LocalDateTime createdAt;

    public GifticonProvider(String name) {
        this.name = name;
    }
}