package com.ssafy.jeolyakmon.user.util;

import org.springframework.stereotype.Component;

import java.security.*;
import java.security.spec.X509EncodedKeySpec;
import java.util.Base64;

@Component
public class KeyUtil {

    /** PEM("-----BEGIN PUBLIC KEY----- ...") → PublicKey */
    public static PublicKey parsePublicKeyFlexible(String pemOrB64) {
        if (pemOrB64 == null) throw new IllegalArgumentException("public key missing");

        // 1) 헤더/푸터 제거 (PEM일 경우)
        String s = pemOrB64
                .replace("-----BEGIN PUBLIC KEY-----", "")
                .replace("-----END PUBLIC KEY-----", "")
                .trim();

        // 2) 흔한 이스케이프 제거 (JSON 이중 이스케이프 등)
        //    "\\n" -> "", "\\r" -> "", 실제 개행/공백 제거
        s = s.replace("\\n", "")
                .replace("\\r", "")
                .replaceAll("\\s", "");

        // 3) Base64URL을 일반 Base64로 정규화 (혹시 클라이언트가 URL-safe로 보냈을 경우)
        //    '-' -> '+', '_' -> '/'
        s = s.replace('-', '+').replace('_', '/');

        // 4) Base64 허용 문자만 남기기 (A-Z a-z 0-9 + / =)
        //    역슬래시(\\), 따옴표(") 등은 모두 제거
        s = s.replaceAll("[^A-Za-z0-9+/=]", "");

        // 5) 패딩 보정 (길이가 4의 배수가 아니면 '=' 채우기)
        int mod = s.length() % 4;
        if (mod != 0) {
            s = s + "====".substring(mod);
        }

        byte[] der = Base64.getDecoder().decode(s);
        try {
            X509EncodedKeySpec spec = new X509EncodedKeySpec(der);
            KeyFactory kf = KeyFactory.getInstance("EC"); // P-256
            return kf.generatePublic(spec);
        } catch (Exception e) {
            throw new IllegalArgumentException("Invalid public key", e);
        }
    }

    /** SHA256withECDSA로 nonce 서명 검증 */
    public static boolean verifySignature(PublicKey pubKey, byte[] nonce, byte[] signatureDer) {
        try {
            Signature sig = Signature.getInstance("SHA256withECDSA");
            sig.initVerify(pubKey);
            sig.update(nonce);
            return sig.verify(signatureDer);
        } catch (Exception e) {
            return false;
        }
    }
}