package com.ssafy.jeolyakmon.user.dto;

import lombok.AllArgsConstructor;
import lombok.Data;

@Data @AllArgsConstructor
public class OneWonStartResponse {
    private String transactionUniqueNo;
    private String accountNo;
}