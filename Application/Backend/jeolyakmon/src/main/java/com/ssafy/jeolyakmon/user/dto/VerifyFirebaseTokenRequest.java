package com.ssafy.jeolyakmon.user.dto;

import jakarta.validation.constraints.NotBlank;
import lombok.AllArgsConstructor;
import lombok.Data;
import lombok.NoArgsConstructor;

@Data
@NoArgsConstructor
@AllArgsConstructor
public class VerifyFirebaseTokenRequest {
    @NotBlank(message = "idToken is required")
    private String idToken;
}


