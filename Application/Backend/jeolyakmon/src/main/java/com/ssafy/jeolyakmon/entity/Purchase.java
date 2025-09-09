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
@Table(name = "purchases")
public class Purchase {

    @Id
    @Column(name = "id", nullable = false)
    private Long id;

    @Column(name = "qty", nullable = false)
    private Integer qty;

    @Column(name = "created_at", nullable = false)
    private Instant createdAt;

    @Column(name = "user_id2", nullable = false)
    private Long userId2;

    @Column(name = "item_id")
    private Long itemId;

}