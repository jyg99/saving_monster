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
@Table(name = "transactions_raw")
public class TransactionsRaw {

    @Id
    @Column(name = "id", nullable = false)
    private Long id;

    @Column(name = "happened_at", nullable = false)
    private Instant happenedAt;

    @Column(name = "amount", nullable = false)
    private Long amount;

    @Column(name = "merchant_name")
    private String merchantName;

    @Column(name = "raw_json", length = 4000)
    private String rawJson;

    @Column(name = "ingested_at", nullable = false)
    private Instant ingestedAt;

    @Column(name = "user_id", nullable = false)
    private Long userId;

    @Column(name = "card_id", nullable = false)
    private Long cardId;

}