package com.ssafy.jeolyakmon.card.dto.Response;

import lombok.*;
import java.time.LocalDate;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
public class TipsDto {

    private LocalDate date;
    private String text;

}
