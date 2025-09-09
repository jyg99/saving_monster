package com.ssafy.jeolyakmon.entity;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.Id;
import jakarta.persistence.Table;
import java.time.Instant;
import lombok.Getter;
import lombok.Setter;

@Getter
@Setter
@Entity
@Table(name = "consents")
public class Consent {

    @Id
    @Column(name = "id", nullable = false)
    private Long id;

    @Column(name = "consent_code", nullable = false, length = 50)
    private String consentCode;

    @Column(name = "version", nullable = false, length = 20)
    private String version;

    @Column(name = "checked_at", nullable = false)
    private Instant checkedAt;

    @Column(name = "user_id", nullable = false)
    private Long userId;

}