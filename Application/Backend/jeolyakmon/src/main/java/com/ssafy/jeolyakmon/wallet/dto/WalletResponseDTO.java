package com.ssafy.jeolyakmon.wallet.dto;

import com.ssafy.jeolyakmon.entity.Wallet;
import lombok.Builder;
import lombok.Getter;

@Getter
public class WalletResponseDTO {

    private final Long userId;
    private final Long gameCash;
    private final Long crystal;

    @Builder
    public WalletResponseDTO(Long userId, Long gameCash, Long crystal) {
        this.userId = userId;
        this.gameCash = gameCash;
        this.crystal = crystal;
    }

    public static WalletResponseDTO fromEntity(Wallet wallet) {
        return WalletResponseDTO.builder()
                .userId(wallet.getId())
                .gameCash(wallet.getGameCash())
                .crystal(wallet.getCrystal())
                .build();
    }
}
