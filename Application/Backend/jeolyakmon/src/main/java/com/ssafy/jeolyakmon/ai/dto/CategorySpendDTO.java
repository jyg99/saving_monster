package com.ssafy.jeolyakmon.ai.dto;

import lombok.*;

@Getter
@Setter
@Builder
@NoArgsConstructor
@AllArgsConstructor
public class CategorySpendDTO {
    private String category; // "식비"
    private Integer amount;  // 15000
}