package com.ssafy.jeolyakmon.wallet.dto;

import java.util.List;
import lombok.AllArgsConstructor;
import lombok.Builder;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
public class CashClaimResponse {
    private long claimed;
    private long newWallet;
    private List<Long> claimedIds;
}