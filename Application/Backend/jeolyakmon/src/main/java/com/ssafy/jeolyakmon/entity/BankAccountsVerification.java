package com.ssafy.jeolyakmon.entity;

import jakarta.persistence.Column;
import jakarta.persistence.Entity;
import jakarta.persistence.FetchType;
import jakarta.persistence.Id;
import jakarta.persistence.JoinColumn;
import jakarta.persistence.MapsId;
import jakarta.persistence.OneToOne;
import jakarta.persistence.Table;
import java.time.Instant;
import lombok.Getter;
import lombok.Setter;

@Getter
@Setter
@Entity
@Table(name = "bank_accounts_verification")
public class BankAccountsVerification {

    @Id
    @Column(name = "bank_account_id", nullable = false)
    private Long id;

    @MapsId
    @OneToOne(fetch = FetchType.LAZY, optional = false)
    @JoinColumn(name = "bank_account_id", nullable = false)
    private BankAccount bankAccounts;

    @Column(name = "verified_at")
    private Instant verifiedAt;

    @Column(name = "one_won_ref", length = 64)
    private String oneWonRef;

    @Column(name = "status", nullable = false, length = 16)
    private String status;

}