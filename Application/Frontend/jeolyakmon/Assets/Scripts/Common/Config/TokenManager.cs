using System;
using System.Collections.Generic;
using UnityEngine;

public static class TokenManager
{
    // 메모리에 저장된 토큰들 (앱 종료 시 자동 삭제)
    private static Dictionary<string, TokenData> memoryTokens = new Dictionary<string, TokenData>();
    
    [System.Serializable]
    private class TokenData
    {
        public string token;
        public string savedTime;
        
        public TokenData(string token, string savedTime)
        {
            this.token = token;
            this.savedTime = savedTime;
        }
    }
    
    // API에서 사용할 JWT 토큰 (자동으로 jwt 토큰을 반환)
    public static string JwtToken => GetToken("jwt");
    
    /// <summary>
    /// 토큰 저장 (모든 토큰을 메모리에만 저장 - 보안 강화)
    /// </summary>
    public static void SaveToken(string tokenType, string token)
    {
        try
        {
            if (string.IsNullOrEmpty(tokenType) || string.IsNullOrEmpty(token))
            {
                Debug.LogError($"[TokenManager] 토큰 저장 실패 - tokenType: '{tokenType}', token: '{(string.IsNullOrEmpty(token) ? "비어있음" : "존재")}'");
                return;
            }
            
            string savedTime = System.DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ");
            memoryTokens[tokenType] = new TokenData(token, savedTime);
            
            Debug.Log($"[TokenManager] ✅ 토큰 저장: {tokenType}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[TokenManager] 토큰 저장 실패: {ex.Message}");
        }
    }
    
    /// <summary>
    /// 토큰 조회
    /// </summary>
    public static string GetToken(string tokenType)
    {
        try
        {
            if (memoryTokens.ContainsKey(tokenType))
            {
                var tokenData = memoryTokens[tokenType];
                return tokenData.token;
            }
            return "";
        }
        catch (Exception ex)
        {
            Debug.LogError($"[TokenManager] 토큰 로드 실패: {ex.Message}");
            return "";
        }
    }
    
    /// <summary>
    /// 모든 토큰 정리
    /// </summary>
    public static void ClearAllTokens()
    {
        try
        {
            int tokenCount = memoryTokens.Count;
            memoryTokens.Clear();
            Debug.Log($"[TokenManager] 🧹 모든 토큰 정리 완료 - {tokenCount}개 삭제");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[TokenManager] 토큰 정리 실패: {ex.Message}");
        }
    }
    
    /// <summary>
    /// 토큰 상태 확인
    /// </summary>
    public static void LogTokenStatus()
    {
        Debug.Log($"🔍 [TokenManager] 토큰 상태: {memoryTokens.Count}개");
        
        if (memoryTokens.Count == 0)
        {
            Debug.Log("   📭 토큰 없음 (로그아웃 상태)");
        }
        else
        {
            Debug.Log($"   💾 활성 토큰: [{string.Join(", ", memoryTokens.Keys)}]");
        }
    }
}