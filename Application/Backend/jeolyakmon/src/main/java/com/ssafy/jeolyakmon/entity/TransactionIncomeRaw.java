package com.ssafy.jeolyakmon.entity;

import jakarta.persistence.*;
import lombok.*;

import java.time.LocalDate;
import java.time.LocalDateTime;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
@Entity
@Table(name = "transaction_income_raw")
public class TransactionIncomeRaw {

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    private Long id;

    @Column(name = "spend_date", nullable = false)
    private LocalDate spendDate;

    @Column(name = "amount", nullable = false)
    private Long amount;

    @Column(name = "banck_No", nullable = false)
    private Long banckNo;

    @Column(name = "spend_time", nullable = false)
    private LocalDateTime spendTime;

    @ManyToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "user_id", nullable = false)
    private User user;

    @Column(name = "merchant_name", nullable = false, length = 255)
    private String merchantName;

    @Column(name = "trans_id", length = 64)
    private String transId;
}