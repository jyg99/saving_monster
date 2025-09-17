package com.ssafy.jeolyakmon.user.util;

public final class PhoneNormalizer {
    private PhoneNormalizer(){}

    /** 예시: 010-1234-5678 -> 01012345678 */
    public static String normalizeBasic(String raw) {
        if (raw == null) return null;
        return raw.replaceAll("[^0-9+]", "");
    }
}