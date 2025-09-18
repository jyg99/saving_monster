package com.ssafy.jeolyakmon.user.dto;

// com/ssafy/jeolyakmon/kyc/dto/OneWonVerifyRequest.java


import jakarta.validation.constraints.NotBlank;
import lombok.Data;

@Data
public class OneWonVerifyRequest {
    @NotBlank
    private String publicId;

    @NotBlank
    private String accountNo;

    /** 인증코드(송금내역 메모의 4자리 숫자) */
    @NotBlank
    private String authCode;
}
