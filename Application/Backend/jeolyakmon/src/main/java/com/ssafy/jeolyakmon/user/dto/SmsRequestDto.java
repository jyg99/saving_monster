package com.ssafy.jeolyakmon.user.dto;

import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.Pattern;
import lombok.Getter;
import lombok.Setter;

@Getter
@Setter
public class SmsRequestDto {

    @NotBlank(message = "전화번호는 필수입니다.")
    // 숫자/+/하이픈 허용 예시 (원하면 더 엄격하게)
    @Pattern(regexp = "^[0-9+\\-]{8,20}$", message = "전화번호 형식이 올바르지 않습니다.")
    private String phone;

    private String purpose; // "signup", "login" 등

    public SmsRequestDto() {}
    public SmsRequestDto(String phone, String purpose) {
        this.phone = phone;
        this.purpose = purpose;
    }
}
