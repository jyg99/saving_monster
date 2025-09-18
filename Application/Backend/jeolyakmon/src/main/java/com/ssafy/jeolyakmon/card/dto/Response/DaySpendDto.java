package com.ssafy.jeolyakmon.card.dto.Response;

import lombok.*;

import java.time.LocalDate;
import java.time.LocalDateTime;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
public class DaySpendDto {

    private LocalDateTime spendTime;
    private String merchantName;
    private Long amount;
    private String catType;
}
