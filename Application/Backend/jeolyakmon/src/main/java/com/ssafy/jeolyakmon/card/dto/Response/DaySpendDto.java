package com.ssafy.jeolyakmon.card.dto.Response;

import com.fasterxml.jackson.annotation.JsonFormat;
import lombok.*;

import java.time.LocalDate;
import java.time.LocalDateTime;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
public class DaySpendDto {
    @JsonFormat(shape = JsonFormat.Shape.STRING, pattern = "yyyy-MM-dd'T'HH:mm:ss")
    private LocalDateTime spendTime;
    private String merchantName;
    private Long amount;
    private String catType;

    public DaySpendDto(LocalDate date, String catType, Long amount) {
        this.spendTime = (date == null) ? null : date.atStartOfDay();
        this.merchantName = null;
        this.amount = amount;
        this.catType = catType;
    }

}
