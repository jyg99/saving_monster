package com.ssafy.jeolyakmon.wallet.dto;

import lombok.Getter;
import lombok.Setter;

@Getter
@Setter
public class WalletAssetUpdateDTO {
    // 증가 또는 감소시킬 양
    private Long amount;
}
