package com.ssafy.jeolyakmon.user.security.filter;

import com.auth0.jwt.interfaces.DecodedJWT;
import jakarta.servlet.FilterChain;
import jakarta.servlet.ServletException;
import jakarta.servlet.http.HttpServletResponse;
import jakarta.servlet.http.HttpServletRequest;
import org.springframework.util.AntPathMatcher;
import org.springframework.web.filter.OncePerRequestFilter;

import java.io.IOException;
import java.time.Instant;
import java.util.List;

/**
 * 민감 경로에서 최근 재인증(토큰 auth_time 신선도)을 강제하는 필터.
 * 이름은 기존 파일명(JWTAuthenticationFilter)을 유지하지만 실제 역할은 Step-up Guard입니다.
 */
public class JWTAuthenticationFilter extends OncePerRequestFilter {

    public record Rule(String pattern, long maxAgeSeconds) {}

    private final List<Rule> rules;
    private final AntPathMatcher matcher = new AntPathMatcher();

    public JWTAuthenticationFilter(List<Rule> rules) {
        this.rules = rules;
    }

    @Override
    protected boolean shouldNotFilter(HttpServletRequest request) {
        String path = request.getRequestURI();
        for (Rule r : rules) {
            if (matcher.match(r.pattern(), path)) return false; // 검사 대상이면 필터 수행
        }
        return true; // 대상 아니면 스킵
    }

    @Override
    protected void doFilterInternal(HttpServletRequest req, HttpServletResponse res, FilterChain chain)
            throws ServletException, IOException {

        DecodedJWT jwt = (DecodedJWT) req.getAttribute("jwt.decoded");
        if (jwt == null) {
            throw new IllegalStateException("UNAUTHENTICATED");
        }

        long authTime = jwt.getClaim("auth_time").asLong();
        long now = Instant.now().getEpochSecond();

        long max = rules.stream()
                .filter(r -> matcher.match(r.pattern(), req.getRequestURI()))
                .mapToLong(Rule::maxAgeSeconds).min().orElse(300);

        if (now - authTime > max) {
            throw new IllegalStateException("STEP_UP_REQUIRED");
        }

        chain.doFilter(req, res);
    }
}
