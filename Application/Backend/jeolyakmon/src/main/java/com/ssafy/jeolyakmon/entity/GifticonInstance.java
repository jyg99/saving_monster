package com.ssafy.jeolyakmon.entity;

import jakarta.persistence.*;
import lombok.*;
import java.time.Instant;
import java.time.LocalDateTime;

@Getter
@Setter
@Entity
@Table(name = "gifticon_instances")
@Builder
@NoArgsConstructor
@AllArgsConstructor
public class GifticonInstance {
    // 상태를 나타내는 Enum

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    private Long id;

    // 어떤 상품 종류에 속하는지 (N:1 관계)
    @ManyToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "product_id")
    private GifticonProduct product;

    // 고유한 기프티콘 번호 (예: 바코드, 시리얼 넘버)
    @Column(name = "serial_number", unique = true, nullable = false)
    private String serialNumber;

    // 이 인스턴스의 현재 상태 (AVAILABLE, ASSIGNED, USED 등)
    @Enumerated(EnumType.STRING)
    @Column(nullable = false)
    private GifticonStatus status;

    // 이 인스턴스가 발행(생성)된 시간
    @Column(nullable = false)
    private LocalDateTime issuedAt;

    // 만료일 (선택 사항)
    private LocalDateTime expiresAt;
}

