package com.ssafy.jeolyakmon.entity;
import jakarta.persistence.*;
import java.time.Instant;
import java.time.LocalDateTime;

import lombok.*;

@Getter
@Setter
@Entity
@AllArgsConstructor
@NoArgsConstructor
@Builder
@Table(name = "gifticon_products")
public class GifticonProduct {

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    private Long id;

    @Column(name = "sku", nullable = false, length = 64) //기프티콘 바코드
    private String sku;

    @Column(name = "name", nullable = false, length = 100)
    private String name;

    @Column(name = "face_value_minor", nullable = false)
    private Long faceValueMinor;

    @Column(name = "price_crystal", nullable = false)
    private Long priceCrystal;

    @Column(name = "image_url")
    private String imageUrl;

    @Column(name = "active", nullable = false)
    private Boolean active;

    @Column(name = "created_at", nullable = false)
    private LocalDateTime createdAt;

    @ManyToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "provider_id")
    private GifticonProvider provider;


}