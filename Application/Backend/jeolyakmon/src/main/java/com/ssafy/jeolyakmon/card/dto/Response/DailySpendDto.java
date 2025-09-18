package com.ssafy.jeolyakmon.card.dto.Response;


import lombok.*;

import java.time.LocalDate;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
public class DailySpendDto {

    private LocalDate date;
    private String category;
    private Long amount;



}
