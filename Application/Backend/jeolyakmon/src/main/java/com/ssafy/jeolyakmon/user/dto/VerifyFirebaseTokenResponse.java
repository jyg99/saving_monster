package com.ssafy.jeolyakmon.user.dto;

import com.fasterxml.jackson.annotation.JsonInclude;
import lombok.AllArgsConstructor;
import lombok.Builder;
import lombok.Data;
import lombok.NoArgsConstructor;

@Data
@Builder
@NoArgsConstructor
@AllArgsConstructor
@JsonInclude(JsonInclude.Include.NON_NULL)
public class VerifyFirebaseTokenResponse {
    private boolean success;
    private String uid;      // Firebase UID
    private String phone;    // 전화번호(없을 수 있음)
    private String message;  // 상태 메시지
    // 필요 시 내부 JWT 추가: private String appJwt;
}