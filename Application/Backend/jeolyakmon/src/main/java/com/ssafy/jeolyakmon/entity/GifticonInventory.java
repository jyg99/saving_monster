package com.ssafy.jeolyakmon.entity;

import jakarta.persistence.*;
import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

@Getter
@Setter
@Entity
@AllArgsConstructor
@NoArgsConstructor
@Table(name = "gifticon_inventory")
public class GifticonInventory {

    @Id @GeneratedValue(strategy = GenerationType.IDENTITY)
    private Long id;

    @ManyToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "user_id")
    private User user;

    // Product 대신 Instance를 직접 참조 (1:1 관계)
    @OneToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "instance_id", unique = true) // 하나의 인스턴스는 한 명의 유저만 가질 수 있음
    private GifticonInstance gifticonInstance;


    public GifticonInventory(User user, GifticonInstance gifticonInstance) {
        this.user = user;
        this.gifticonInstance = gifticonInstance;
    }
}