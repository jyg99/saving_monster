package com.ssafy.jeolyakmon.user.util;

public final class PhoneNormalizer {
    private PhoneNormalizer(){}

    /** 예시: +821012345678  -> 821012345678  */
    public static String normalizeBasic(String raw) {
        if (raw == null) return null;

        String s = raw.trim();
        s = s.replaceFirst("^\\++", "");

        return s;
    }
}