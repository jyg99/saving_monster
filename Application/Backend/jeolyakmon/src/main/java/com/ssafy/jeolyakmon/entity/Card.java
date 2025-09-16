package com.ssafy.jeolyakmon.entity;

import jakarta.persistence.*;
import lombok.Getter;
import lombok.Setter;

@Getter
@Setter
@Entity
@Table(name = "cards")
public class Card {

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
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

    @Column(name = "account_no", nullable = false)
    private Long accountNo;
}