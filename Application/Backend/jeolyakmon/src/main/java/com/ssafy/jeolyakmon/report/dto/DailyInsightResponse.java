package com.ssafy.jeolyakmon.report.dto;

import lombok.*;
import java.util.List;

@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
public class DailyInsightResponse {
    private List<String> tips; // FastAPI가 반환하는 2줄 요약

}
