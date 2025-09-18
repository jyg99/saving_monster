package com.ssafy.jeolyakmon.user.service;

public interface OtpNotifier {
    void send(String phone, String text);
}
