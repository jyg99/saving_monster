package com.ssafy.jeolyakmon.user.dto;

import jakarta.validation.constraints.NotBlank;
import jakarta.validation.constraints.Size;
import lombok.Data;

public class LoginDtos {

    @Data
    public static class EnrollRequest {
        @NotBlank
        private String publicId;

        @NotBlank @Size(max=100)
        private String deviceId;

        /** X.509 SubjectPublicKeyInfo PEM (예: "-----BEGIN PUBLIC KEY-----\n...\n-----END PUBLIC KEY-----") */
        @NotBlank
        private String publicKeyPem;
    }

    @Data
    public static class LoginStartRequest {
        private String publicId;
        @NotBlank @Size(max=100)
        private String deviceId;
    }

    @Data
    public static class LoginStartResponse {
        private String nonceBase64; // 서버가 준 32바이트 랜덤을 Base64로
        public LoginStartResponse(String nonceBase64){ this.nonceBase64=nonceBase64; }
    }

    @Data
    public static class LoginFinishRequest {
        private String publicId;
        @NotBlank @Size(max=100)
        private String deviceId;

        @NotBlank
        private String nonceBase64;

        /** ECDSA 서명(Base64, DER 인코딩 일반적) */
        @NotBlank
        private String signatureBase64;
    }

    @Data
    public static class TokenResponse {
        private String accessToken;
        private String refreshToken;
        public TokenResponse(String at, String rt){ this.accessToken=at; this.refreshToken=rt; }
    }
}