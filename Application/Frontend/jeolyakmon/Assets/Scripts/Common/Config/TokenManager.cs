public static class TokenManager
{
    // 로그인 기능 구현 후, 여기에 실제 토큰을 저장하게 됩니다.
    public static string JwtToken { get; set; } = null; 
}

// 로그인 성공 후 콜백 함수 내에서
//string receivedToken = "서버로부터 받은 실제 JWT 값";
//TokenManager.JwtToken = receivedToken;