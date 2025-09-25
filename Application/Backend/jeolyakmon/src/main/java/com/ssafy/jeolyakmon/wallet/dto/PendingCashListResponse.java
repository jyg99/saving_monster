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
public class PendingCashListResponse {
    private List<DailyCashDto> items;
    private long totalUnclaimed;
}
