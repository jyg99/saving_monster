package com.ssafy.jeolyakmon.user.dto;

import lombok.Getter;
import org.springframework.http.HttpStatus;

@Getter
public class ApiResponse<T> {

    private final int statusCode;

    private final String message;

    private final T data;

    private ApiResponse(HttpStatus status, String message, T data) {
        this.statusCode = status.value();
        this.message = message;
        this.data = data;
    }

    public static <T> ApiResponse<T> success(T data) {
        return new ApiResponse<>(HttpStatus.OK, "요청에 성공했습니다.", data);
    }


    public static <T> ApiResponse<T> success() {
        return new ApiResponse<>(HttpStatus.OK, "요청에 성공했습니다.", null);
    }

    public static <T> ApiResponse<T> error(HttpStatus status, String message) {
        return new ApiResponse<>(status, message, null);
    }





}
