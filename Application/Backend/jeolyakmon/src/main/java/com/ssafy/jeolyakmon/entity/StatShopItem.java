package com.ssafy.jeolyakmon.entity;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.Id;
import jakarta.persistence.Table;
import lombok.Getter;
import lombok.Setter;

@Getter
@Setter
@Entity
@Table(name = "stat_shop_items")
public class StatShopItem {

    @Id
    @Column(name = "id", nullable = false)
    private Long id;

    @Column(name = "stat_type", length = 10)
    private String statType;

    @Column(name = "value")
    private Integer value;

    @Column(name = "price_cash", nullable = false)
    private Long priceCash;

}