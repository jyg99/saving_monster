package com.ssafy.jeolyakmon.wallet.dto;

import java.time.LocalDate;
import lombok.AllArgsConstructor;
import lombok.Builder;
import lombok.Getter;
import lombok.NoArgsConstructor;

@Builder
@AllArgsConstructor
@NoArgsConstructor
@Getter
public class DailyCashDto {
    private Long id;
    private LocalDate date;
    private long amount;
    private boolean received;
}
