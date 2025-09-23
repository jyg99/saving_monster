package com.ssafy.jeolyakmon.entity;

import jakarta.persistence.*;
import jakarta.persistence.UniqueConstraint;
import lombok.Getter;
import lombok.Setter;

import java.time.LocalDateTime;

@Getter
@Setter
@Entity
@Table(name = "user_device", uniqueConstraints = {
        @UniqueConstraint(name="uk_user_device", columnNames = {"user_id", "device_id"})
})
public class UserDevice {

    @Id @GeneratedValue(strategy = GenerationType.IDENTITY)
    private Long id;

    @ManyToOne(optional=false, fetch = FetchType.LAZY)
    @JoinColumn(name="user_id", nullable=false)
    private User user;

    @Column(name="device_id", nullable=false, length=100)
    private String deviceId; // 클라이언트가 생성/유지하는 고유 ID

    @Lob
    @Column(name="public_key_pem", nullable=false)
    private String publicKeyPem; // "-----BEGIN PUBLIC KEY----- ..."

    @Column(name="registered_at", nullable=false)
    private LocalDateTime registeredAt;

    @Column(name="revoked", nullable=false)
    private boolean revoked;

    @Column(name="last_used_at")
    private LocalDateTime lastUsedAt;

    @PrePersist
    void onCreate() { if (registeredAt == null) registeredAt = LocalDateTime.now(); }
}