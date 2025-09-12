package com.ssafy.jeolyakmon.entity;

import jakarta.persistence.*;
import lombok.Getter;
import lombok.Setter;

@Getter
@Setter
@Entity
@Table(name = "bank_accounts")
public class BankAccount {

    @Id
    @GeneratedValue(strategy = GenerationType.IDENTITY)
    private Long id;

    @Column(name = "bank_code", nullable = false, length = 20)
    private String bankCode;

    @Column(name = "account_no", nullable = false, length = 64)
    private String accountNo;

    @Column(name = "account_type", nullable = false, length = 20)
    private String accountType;

    @Column(name = "user_id", nullable = false)
    private Long userId;

}