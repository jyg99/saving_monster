package com.ssafy.jeolyakmon.entity;

import jakarta.persistence.*;

import java.time.Instant;
import java.time.LocalDate;
import java.time.LocalDateTime;

import lombok.Getter;
import lombok.Setter;
import lombok.ToString;

@Getter
@Setter
@ToString(of = {
        "spendDate","spendTime","amount","catType","merchantName",
        "userId","cardId","transactionType","transId"
})
@Entity
@Table(
        name = "transactions_raw",
        uniqueConstraints = {
                @UniqueConstraint(
                        name = "ux_tr_user_trans",
                        columnNames = {"user_id", "trans_id"}
                )
        },
        indexes = {
                @Index(name = "ix_tr_user_date", columnList = "user_id, spend_date")
        }
)
public class TransactionsRaw {

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    private Long id;

    @Column(name="spend_date", nullable=false)
    private LocalDate spendDate;

    @Column(name = "spend_time", nullable = false)
    private LocalDateTime spendTime;

    @Column(name = "amount", nullable = false)
    private Long amount;

    @Column(name="cat_type" , nullable=false)
    private String catType;

    @Column(name = "merchant_name", nullable = false)
    private String merchantName;

    @Column(name = "user_id", nullable = false)
    private Long userId;

    @Column(name = "card_id", nullable = false)
    private Long cardId;

    @Column(name = "trans_id", length = 64) // nullable=true가 기본
    private String transId;
}