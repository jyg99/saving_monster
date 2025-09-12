package com.ssafy.jeolyakmon.user.dto;

import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.Pattern;
import lombok.Getter;

@Getter
public class SmsVerifyDto {

    @NotBlank(message = "전화번호는 필수입니다.")
    @Pattern(regexp = "^[0-9+\\-]{8,20}$", message = "전화번호 형식이 올바르지 않습니다.")
    private String phone;

    @NotBlank(message = "인증코드는 필수입니다.")
    @Pattern(regexp = "^\\d{4,8}$", message = "인증코드는 숫자 4~8자리입니다.")
    private String code;

    public SmsVerifyDto() {}
    public SmsVerifyDto(String phone, String code) {
        this.phone = phone;
        this.code = code;
    }
}
