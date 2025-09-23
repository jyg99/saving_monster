package com.ssafy.jeolyakmon.entity;

import com.github.f4b6a3.ulid.UlidCreator;
import jakarta.persistence.*;

import java.time.Instant;
import java.time.LocalDate;
import java.time.LocalDateTime;

import lombok.Getter;
import lombok.Setter;

@Getter
@Setter
@Entity
@Table(
        name = "users",
        indexes = {
                @Index(name = "ux_users_public_id", columnList = "public_id", unique = true)
        }
)
public class User {

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    private Long id;

    @Column(name = "name", nullable = false, length = 100)
    private String name;

    @Column(name = "phone_enc", nullable = false, columnDefinition = "VARBINARY(512)")
    private byte[] phoneEnc;

    @Column(name = "created_at", nullable = false)
    private LocalDateTime createdAt;

    @Column(name = "user_key", length = 40)
    private String userKey;

    @Column(name = "total_saving")
    private Long totalSaving;

    @Column(name = "public_id", nullable = false, length = 26, updatable = false, unique = true)
    private String publicId;

    @PrePersist
    public void onCreate() {
        if (createdAt == null) {
            createdAt = LocalDateTime.now();
        }

        if (publicId == null) {
            // 26자 Crockford Base32 ULID 생성
            publicId = UlidCreator.getMonotonicUlid().toString();
        }

    }


}