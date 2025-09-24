package com.ssafy.jeolyakmon.card.dto.Response;

import java.util.List;
import lombok.AllArgsConstructor;
import lombok.Data;
import lombok.NoArgsConstructor;

@Data
@NoArgsConstructor
@AllArgsConstructor
public class TxClassifyResponse {
    private List<Result> results;

    @Data
    @NoArgsConstructor
    @AllArgsConstructor
    public static class Result {
        private String transId;
        private String merchantName;
        private String catType;
    }
}
