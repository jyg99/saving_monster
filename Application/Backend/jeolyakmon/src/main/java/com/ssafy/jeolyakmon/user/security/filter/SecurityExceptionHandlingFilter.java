package com.ssafy.jeolyakmon.user.security.filter;

import com.auth0.jwt.exceptions.JWTVerificationException;
import jakarta.servlet.FilterChain;
import jakarta.servlet.ServletException;
import jakarta.servlet.http.HttpServletResponse;
import jakarta.servlet.http.HttpServletRequest;
import org.springframework.http.MediaType;
import org.springframework.http.HttpStatus;
import org.springframework.security.access.AccessDeniedException;
import org.springframework.web.filter.OncePerRequestFilter;

import java.io.IOException;
import java.nio.charset.StandardCharsets;

public class SecurityExceptionHandlingFilter extends OncePerRequestFilter {

    @Override
    protected void doFilterInternal(HttpServletRequest req, HttpServletResponse res, FilterChain chain)
            throws ServletException, IOException {
        try {
            chain.doFilter(req, res);
        } catch (JWTVerificationException e) {
            write(res, HttpServletResponse.SC_UNAUTHORIZED, "INVALID_TOKEN", e.getMessage());
        } catch (IllegalStateException e) { // 우리 로직에서 던지는 예외(예: STEP_UP_REQUIRED/UNAUTHENTICATED)
            write(res, HttpServletResponse.SC_UNAUTHORIZED, "AUTH_ERROR", e.getMessage());
        } catch (AccessDeniedException e) {
            write(res, HttpServletResponse.SC_FORBIDDEN, "ACCESS_DENIED", "권한이 없습니다.");
        }
    }

    private void write(HttpServletResponse res, int status, String code, String msg) throws IOException {
        res.setStatus(status);
        res.setContentType(MediaType.APPLICATION_JSON_VALUE);
        res.setCharacterEncoding(StandardCharsets.UTF_8.name());
        String body = "{\"success\":false,\"code\":\"" + esc(code) + "\",\"message\":\"" + esc(msg) + "\"}";
        res.getWriter().write(body);
    }

    private String esc(String s) { return s == null ? "" : s.replace("\"","\\\""); }
}
