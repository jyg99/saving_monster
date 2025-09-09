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
@Table(name = "cards")
public class Card {

    @Id
    @Column(name = "id", nullable = false)
    private Long id;

    @Column(name = "issuer", nullable = false, length = 50)
    private String issuer;

    @Column(name = "card_no", nullable = false, length = 64)
    private String cardNo;

    @Column(name = "cvc", nullable = false, length = 10)
    private String cvc;

    @Column(name = "selected", nullable = false)
    private Byte selected;

    @Column(name = "user_id", nullable = false)
    private Long userId;

}