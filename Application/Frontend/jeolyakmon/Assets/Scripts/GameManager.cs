using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.IO;
using System;
using System.Collections.Generic;
public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    public string baseUrl="https://j13c106.p.ssafy.io/api/";

    public int ablityIndex = 1;
    public string uuid = "01K5RAMQMC51KTG4BACNRXVCDR"; // 테스트/개발용 고정 ID (게임 기능들에서 사용)
    public int selectedPetId=1;
    
    // 현재 로그인한 사용자의 실제 publicId (로그인 인증에서만 사용)
    private string currentUserPublicId;
    
    // 파일 경로들
    private static string KeyDir => Path.Combine(Application.persistentDataPath, "keys");
    private static string PublicIdPath => Path.Combine(KeyDir, "device.publicid");
    
    private Button returnMainBtn;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);

            SceneManager.sceneLoaded += OnSceneLoadedGM;
            
            // 앱 시작 시 토큰 상태 확인
            Debug.Log("🚀 [GameManager] 앱 시작 - 토큰 상태 확인");
            LogAllTokens();
        }
        else
        {
            Destroy(gameObject); // 중복 인스턴스가 있으면 파괴
        }
        
    }
    
    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            Debug.Log("📱 [GameManager] 앱 일시정지");
            LogAllTokens();
        }
    }
    
    private void OnApplicationFocus(bool hasFocus)
    {
        // 불필요한 포커스 변경 로그 제거 - 너무 빈번함
    }
    
    private void OnDestroy()
    {
        Debug.Log("💀 [GameManager] GameManager 인스턴스 파괴 - 최종 토큰 상태");
        LogAllTokens();
        
        SceneManager.sceneLoaded -= OnSceneLoadedGM;
    }

    private void OnSceneLoadedGM(Scene scene, LoadSceneMode mode)
    {
        // 씬에 있는 버튼 다시 찾고 이벤트 등록
        Debug.Log("OnSceneLoaded GM occurred");
        
        // 회원가입 씬에서만 토큰 상태 확인
        if (scene.name.Contains("Signup") || scene.name.Contains("4."))
        {
            LogAllTokens();
        }
        GameObject btnObj = GameObject.FindWithTag("ReturnMainBtn");
        if (btnObj != null)
        {
            returnMainBtn = btnObj.GetComponent<Button>();
            if (returnMainBtn != null)
            {
                returnMainBtn.onClick.RemoveAllListeners();
                returnMainBtn.onClick.AddListener(ReturnHome);
            }
        }
        else
        {
            Debug.LogWarning("ReturnMainBtn 태그를 가진 버튼을 씬에서 찾을 수 없습니다.");
        }
    }
    public void ReturnHome()
    {
        SceneManager.LoadScene("2.Main");
    }
    
    /// <summary>
    /// 디버그용: 콘솔에서 토큰 상태 확인
    /// </summary>
    public static void CheckTokens()
    {
        LogAllTokens();
    }
    
    /// <summary>
    /// 모든 토큰 정리 (로그인 시 중복 방지용)
    /// </summary>
    public static void ClearAllTokens()
    {
        try
        {
            // 메모리 저장소 토큰 정리 (모든 토큰이 메모리에만 저장됨)
            int memoryTokenCount = memoryTokens.Count;
            memoryTokens.Clear();
            
            Debug.Log($"[GameManager] 🧹 메모리 토큰 정리 완료 - {memoryTokenCount}개 삭제");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[GameManager] 토큰 정리 실패: {ex.Message}");
        }
    }
    
    /// <summary>
    /// publicId 조회 (로그인 인증용) - 파일 우선, PIN 불필요
    /// 게임 기능들은 uuid를 직접 사용하고, 로그인 인증만 이 메서드 사용
    /// </summary>
    public string GetPublicId()
    {
        // 1순위: 파일에서 로드 (평문)
        string filePublicId = LoadPublicIdFromFile();
        if (!string.IsNullOrEmpty(filePublicId))
        {
            Debug.Log($"[GameManager] 파일에서 publicId 로드 성공: {filePublicId}");
            return filePublicId;
        }
        
        // 2순위: SignupService에서 서버로부터 받은 실제 publicId (메모리, 휘발성)
        if (SignupService.Instance != null && !string.IsNullOrEmpty(SignupService.Instance.userPublicId))
        {
            // 파일에 저장하여 다음번에는 파일에서 로드되도록
            if (SavePublicIdToFile(SignupService.Instance.userPublicId))
            {
                Debug.Log($"[GameManager] SignupService publicId를 파일로 영구 저장: {SignupService.Instance.userPublicId}");
            }
            return SignupService.Instance.userPublicId;
        }
        
        // 3순위: 현재 사용자 publicId (로그인 시 설정된 값)
        if (!string.IsNullOrEmpty(currentUserPublicId))
        {
            Debug.Log($"[GameManager] 현재 사용자 publicId 사용: {currentUserPublicId}");
            return currentUserPublicId;
        }
        
        // 4순위: 하드코딩된 폴백값 (최후의 수단, 개발/테스트용)
        Debug.LogWarning("[GameManager] 폴백값 사용 - 실서비스에서는 위험!");
        return "01K5RAMQMC51KTG4BACNRXVCDR";
    }
    
    /// <summary>
    /// 로그인 시 현재 사용자 publicId 설정
    /// </summary>
    public void SetCurrentUserPublicId(string publicId)
    {
        currentUserPublicId = publicId;
        Debug.Log($"[GameManager] 현재 사용자 publicId 설정: {publicId}");
    }
    
    /// <summary>
    /// 로그아웃 시 사용자 데이터 초기화
    /// </summary>
    public void ClearCurrentUser()
    {
        currentUserPublicId = null;
        Debug.Log("[GameManager] 현재 사용자 데이터 초기화");
    }
    
    /// <summary>
    /// 파일에서 publicId 로드 (단순 텍스트) - 정적 메서드
    /// </summary>
    public static string LoadPublicIdFromFile()
    {
        try
        {
            Debug.Log($"[GameManager] Application.persistentDataPath: {Application.persistentDataPath}");
            Debug.Log($"[GameManager] KeyDir: {KeyDir}");
            Debug.Log($"[GameManager] PublicId 파일 경로: {PublicIdPath}");
            
            if (!File.Exists(PublicIdPath))
            {
                Debug.Log("[GameManager] device.publicid 파일이 존재하지 않음");
                
                // 다른 가능한 경로들도 확인
                string altPath1 = Path.Combine(Application.persistentDataPath, "device.publicid");
                string altPath2 = Path.Combine(Application.dataPath, "keys", "device.publicid");
                Debug.Log($"[GameManager] 대안 경로1 확인: {altPath1} -> {File.Exists(altPath1)}");
                Debug.Log($"[GameManager] 대안 경로2 확인: {altPath2} -> {File.Exists(altPath2)}");
                
                return "";
            }
            
            Debug.Log($"[GameManager] 파일 존재 확인됨, 읽기 시도...");
            string publicId = File.ReadAllText(PublicIdPath).Trim();
            Debug.Log($"[GameManager] 파일에서 읽은 원본 데이터: '{publicId}' (길이: {publicId.Length})");
            
            if (!string.IsNullOrEmpty(publicId))
            {
                Debug.Log($"[GameManager] ✅ 파일에서 publicId 로드 성공: {publicId}");
                return publicId;
            }
            else
            {
                Debug.LogWarning("[GameManager] 파일은 존재하지만 내용이 비어있음");
            }
            
            return "";
        }
        catch (Exception ex)
        {
            Debug.LogError($"[GameManager] publicId 파일 로드 실패: {ex.Message}");
            return "";
        }
    }
    
    /// <summary>
    /// 파일에 publicId 저장 (단순 텍스트)
    /// </summary>
    public static bool SavePublicIdToFile(string publicId)
    {
        try
        {
            if (string.IsNullOrEmpty(publicId))
            {
                Debug.LogError("[GameManager] publicId가 비어있음");
                return false;
            }
            
            // keys 디렉토리 생성
            if (!Directory.Exists(KeyDir))
            {
                Directory.CreateDirectory(KeyDir);
                Debug.Log($"[GameManager] keys 디렉토리 생성: {KeyDir}");
            }
            
            // 단순 텍스트로 저장
            File.WriteAllText(PublicIdPath, publicId);
            Debug.Log($"[GameManager] ✅ publicId 파일 저장 성공: {publicId}");
            
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[GameManager] publicId 파일 저장 실패: {ex.Message}");
            return false;
        }
    }
    
    // JWT 토큰을 메모리에만 저장 (앱 종료 시 자동 삭제)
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
    
    /// <summary>
    /// 토큰 저장 - JWT는 메모리에만, 나머지는 PlayerPrefs에 저장
    /// </summary>
    public static void SaveTokenToFile(string tokenType, string token)
    {
        try
        {
            if (string.IsNullOrEmpty(tokenType) || string.IsNullOrEmpty(token))
            {
                Debug.LogError($"[GameManager] 토큰 저장 실패 - tokenType: '{tokenType}', token: '{(string.IsNullOrEmpty(token) ? "비어있음" : "존재")}'");
                return;
            }
            
            string savedTime = System.DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ");
            
            // 모든 토큰을 메모리에만 저장 (보안 최우선)
            memoryTokens[tokenType] = new TokenData(token, savedTime);
            
            if (tokenType.Contains("jwt"))
            {
                Debug.Log($"[GameManager] ✅ JWT 토큰 메모리 저장 - {tokenType} (길이: {token.Length})");
            }
            else if (tokenType == "refresh_token")
            {
                Debug.Log($"[GameManager] ✅ Refresh 토큰 메모리 저장 - {tokenType} (길이: {token.Length}) [보안 강화: 앱 종료 시 삭제]");
            }
            else
            {
                Debug.Log($"[GameManager] ✅ 액세스 토큰 메모리 저장 - {tokenType} (길이: {token.Length})");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[GameManager] 토큰 저장 실패: {ex.Message}");
        }
    }
    
    /// <summary>
    /// 토큰 로드 - JWT는 메모리에서, 나머지는 PlayerPrefs에서 로드
    /// </summary>
    public static string LoadTokenFromFile(string tokenType)
    {
        try
        {
            // 모든 토큰을 메모리에서 로드 (보안 강화)
            if (memoryTokens.ContainsKey(tokenType))
            {
                var tokenData = memoryTokens[tokenType];
                Debug.Log($"[GameManager] 토큰 메모리 로드 성공 - {tokenType}");
                return tokenData.token;
            }
            else
            {
                Debug.Log($"[GameManager] 토큰이 메모리에 없음 - {tokenType} [앱 재시작으로 삭제됨]");
                return "";
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[GameManager] 토큰 로드 실패: {ex.Message}");
            return "";
        }
    }
    
    /// <summary>
    /// 메모리에 저장된 JWT 토큰 목록 확인
    /// </summary>
    public static void LogMemoryTokens()
    {
        Debug.Log($"[GameManager] 📋 메모리 토큰 상태 (총 {memoryTokens.Count}개):");
        foreach (var kvp in memoryTokens)
        {
            Debug.Log($"  - {kvp.Key}: 길이 {kvp.Value.token.Length}, 저장 시간 {kvp.Value.savedTime}");
        }
    }
    
    /// <summary>
    /// 저장된 모든 토큰 상태 확인 (영구 저장소 + 메모리)
    /// </summary>
    public static void LogAllTokens()
    {
        Debug.Log($"🔍 [GameManager] 토큰 상태: 메모리 {memoryTokens.Count}개 (모든 토큰 메모리 저장으로 보안 강화)");
        
        // 상세 정보는 필요시에만 출력
        if (memoryTokens.Count == 0)
        {
            Debug.Log("   📭 모든 토큰 삭제됨 (정상: 앱 재시작 또는 로그아웃)");
        }
        else if (memoryTokens.Count > 0)
        {
            Debug.Log($"   💾 활성 토큰: [{string.Join(", ", memoryTokens.Keys)}]");
        }
    }
}
