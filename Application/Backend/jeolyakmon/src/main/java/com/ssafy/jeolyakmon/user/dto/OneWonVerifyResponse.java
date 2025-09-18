package com.ssafy.jeolyakmon.user.dto;

import lombok.AllArgsConstructor;
import lombok.Data;

@Data @AllArgsConstructor
public class OneWonVerifyResponse {
    /** SUCCESS / FAIL */
    private String status;
    private String transactionUniqueNo;
    private String accountNo;
}