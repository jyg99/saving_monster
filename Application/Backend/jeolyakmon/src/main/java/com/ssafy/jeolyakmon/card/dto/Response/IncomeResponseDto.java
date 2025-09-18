package com.ssafy.jeolyakmon.card.dto.Response;

import lombok.*;

import java.time.LocalDate;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
public class IncomeResponseDto {
    private Long amount;
    private LocalDate date;
    private String time;
    private String merchantName;
}
