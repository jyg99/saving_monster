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
@Table(name = "gifticon_products")
public class GifticonProduct {

    @Id
    @Column(name = "id", nullable = false)
    private Long id;

    @Column(name = "sku", nullable = false, length = 64)
    private String sku;

    @Column(name = "name", nullable = false, length = 100)
    private String name;

    @Column(name = "face_value_minor", nullable = false)
    private Long faceValueMinor;

    @Column(name = "price_crystal", nullable = false)
    private Long priceCrystal;

    @Column(name = "image_url")
    private String imageUrl;

    @Column(name = "stock_policy", nullable = false, length = 16)
    private String stockPolicy;

    @Column(name = "active", nullable = false)
    private Byte active;

    @Column(name = "created_at", nullable = false)
    private Instant createdAt;

    @Column(name = "provider_id")
    private Long providerId;

}