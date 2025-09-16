package com.ssafy.jeolyakmon.wallet.dto;

import lombok.Getter;
import lombok.Setter;

@Getter
@Setter
public class WalletUpdateRequestDTO {
    private Long gameCash;
    private Long crystal;
}
