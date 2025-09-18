package com.ssafy.jeolyakmon.user.dto;


import jakarta.validation.constraints.NotBlank;
import lombok.Data;

@Data
public class OneWonStartRequest {
    /** 우리 시스템의 사용자 식별자: publicId 또는 userId(둘 중 하나 정책에 맞게) */
    @NotBlank
    private String publicId;

    /** 계좌번호(16자리 형식) */
    @NotBlank
    private String accountNo;

}
