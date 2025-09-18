package com.ssafy.jeolyakmon.ai.dto;

import com.fasterxml.jackson.annotation.JsonFormat;
import lombok.*;

import java.time.LocalDate;
import java.util.List;

@Getter
@Setter
@Builder
@NoArgsConstructor
@AllArgsConstructor
public class UserStateResponse {

    private String username;

    @JsonFormat(shape = JsonFormat.Shape.STRING, pattern = "yyyy-MM-dd")
    private LocalDate today;

    private Long monthlyBudget;        // 이번 달 전체 예산(월 한도)
    private Long monthToDateSpend;     // 1일~today까지 누적 지출(MTD)
    private Integer stage;
    private Long yDailyBudget;
    private Long yDailySpend;
    private Long yCash;

    private Long totalSavings;

    private PetInfoDTO petInfo;               // 펫 정보
    private List<CategorySpendDTO> dailySpend; // 어제 카테고리 지출

    @JsonFormat(shape = JsonFormat.Shape.STRING, pattern = "yyyy-MM-dd")
    private LocalDate periodStart;        // "2025-09-01"

    @JsonFormat(shape = JsonFormat.Shape.STRING, pattern = "yyyy-MM-dd")
    private LocalDate asOfDate;           // "2025-09-15"
}