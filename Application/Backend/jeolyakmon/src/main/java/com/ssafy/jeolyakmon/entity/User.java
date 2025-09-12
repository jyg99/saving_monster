package com.ssafy.jeolyakmon.entity;

import jakarta.persistence.*;

import java.time.Instant;
import lombok.Getter;
import lombok.Setter;

@Getter
@Setter
@Entity
@Table(name = "users")
public class User {

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    @Column(name = "id", nullable = false)
    private Long id;

    @Column(name = "name", nullable = false, length = 100)
    private String name;

    @Column(name = "rrn7_enc", nullable = false, length = 512)
    private String rrn7Enc;

    @Column(name = "phone_enc", nullable = false, length = 512)
    private String phoneEnc;

    @Column(name = "created_at", nullable = false)
    private Instant createdAt;

    @Column(name = "user_key", length = 64)
    private String userKey;

    @Column(name = "total_saving")
    private Long totalSaving;

    @Column(name = "public_id")
    private String publicId;
}