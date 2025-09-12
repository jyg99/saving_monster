package com.ssafy.jeolyakmon.shop.error;

public class InsufficientFundsException extends RuntimeException {
    /**
     * 기본 생성자
     */
    public InsufficientFundsException() {
        super("재화가 부족합니다.");
    }

    /**
     * 에러 메시지를 포함하는 생성자
     * @param message 예외에 대한 상세 메시지
     */
    public InsufficientFundsException(String message) {
        super(message);
    }
}
