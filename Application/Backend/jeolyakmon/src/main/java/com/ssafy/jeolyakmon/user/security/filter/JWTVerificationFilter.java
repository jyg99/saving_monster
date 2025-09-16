package com.ssafy.jeolyakmon.user.security.filter;

import com.auth0.jwt.interfaces.DecodedJWT;
import com.ssafy.jeolyakmon.user.service.TokenService;
import jakarta.servlet.FilterChain;
import jakarta.servlet.ServletException;
import jakarta.servlet.http.HttpServletResponse;
import jakarta.servlet.http.HttpServletRequest;
import lombok.RequiredArgsConstructor;
import org.springframework.http.HttpHeaders;
import org.springframework.security.authentication.UsernamePasswordAuthenticationToken;
import org.springframework.security.core.authority.SimpleGrantedAuthority;
import org.springframework.security.core.context.SecurityContextHolder;
import org.springframework.util.AntPathMatcher;
import org.springframework.web.filter.OncePerRequestFilter;

import java.io.IOException;
import java.util.List;

@RequiredArgsConstructor
public class JWTVerificationFilter extends OncePerRequestFilter {

    private final TokenService tokenService;

    /** 토큰 없이 통과시킬 엔드포인트(로그인/가입/헬스체크 등) */
    private final List<Skip> skipMatchers;

    private final AntPathMatcher matcher = new AntPathMatcher();

    /** 컨트롤러에서 @AuthenticationPrincipal 로 받을 수 있는 주체 */
    public record JwtPrincipal(Long userId, String deviceId, DecodedJWT jwt) {}

    public record Skip(String pattern, String httpMethod) {}

    @Override
    protected boolean shouldNotFilter(HttpServletRequest request) {
        String path = request.getRequestURI();
        String method = request.getMethod();
        for (Skip s : skipMatchers) {
            if ((s.httpMethod() == null || s.httpMethod().equalsIgnoreCase(method)) &&
                    matcher.match(s.pattern(), path)) {
                return true;
            }
        }
        return false;
    }

    @Override
    protected void doFilterInternal(HttpServletRequest req, HttpServletResponse res, FilterChain chain)
            throws ServletException, IOException {

        String auth = req.getHeader(HttpHeaders.AUTHORIZATION);
        if (auth != null && auth.startsWith("Bearer ")) {
            String token = auth.substring(7);

            // 1) 서명/만료/issuer 검증
            DecodedJWT jwt = tokenService.verifyAccess(token);

            // 2) (옵션) 디바이스 바인딩 헤더와 비교
            String deviceId = jwt.getClaim("did").asString();
            String deviceHeader = req.getHeader("X-Device-Id");
            if (deviceHeader != null && !deviceHeader.equals(deviceId)) {
                throw new com.auth0.jwt.exceptions.JWTVerificationException("DEVICE_MISMATCH");
            }

            // 3) SecurityContext 설정
            Long userId = Long.valueOf(jwt.getSubject());
            var principal = new JwtPrincipal(userId, deviceId, jwt);
            var authToken = new UsernamePasswordAuthenticationToken(
                    principal, null, List.of(new SimpleGrantedAuthority("ROLE_USER")));
            SecurityContextHolder.getContext().setAuthentication(authToken);

            // 4) Step-up 가드가 쓰도록 전달
            req.setAttribute("jwt.decoded", jwt);
        }

        chain.doFilter(req, res);
    }
}
