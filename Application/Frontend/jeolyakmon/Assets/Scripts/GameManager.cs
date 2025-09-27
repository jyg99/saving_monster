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
    public string userPublicId = ""; // 현재 로그인한 사용자의 publicId (로그인 후에만 설정됨)
    public int selectedPetId=1;

    public String accessToken = "";

    public String refreshToken = "";
    
    
    // 파일 경로들 (저장 로직은 유지, publicId는 저장하지 않음)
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
            TokenManager.LogTokenStatus();
            
            // 로그인 후 Scene 전환 시 임시 저장된 publicId 복원
            RestoreTempPublicId();
        }
        else
        {
            Destroy(gameObject); // 중복 인스턴스가 있으면 파괴
        }
        
    }
    
    /// <summary>
    /// Scene 전환 후 임시 저장된 publicId 복원
    /// </summary>
    private void RestoreTempPublicId()
    {
        string tempPublicId = PlayerPrefs.GetString("temp_login_publicId", "");
        if (!string.IsNullOrEmpty(tempPublicId))
        {
            Debug.Log($"[GameManager] 🔄 임시 저장된 publicId 복원: {tempPublicId}");
            userPublicId = tempPublicId;
            
            // 사용 후 즉시 삭제 (보안)
            PlayerPrefs.DeleteKey("temp_login_publicId");
            PlayerPrefs.Save();
            Debug.Log("[GameManager] 🗑️ 임시 publicId 정리 완료");
        }
        else
        {
            Debug.Log("[GameManager] 복원할 임시 publicId 없음");
        }
    }
    
    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            Debug.Log("📱 [GameManager] 앱 일시정지");
            TokenManager.LogTokenStatus();
        }
    }
    
    private void OnApplicationFocus(bool hasFocus)
    {
        // 불필요한 포커스 변경 로그 제거 - 너무 빈번함
    }
    
    private void OnDestroy()
    {
        Debug.Log("💀 [GameManager] GameManager 인스턴스 파괴 - 최종 토큰 상태");
        TokenManager.LogTokenStatus();
        
        SceneManager.sceneLoaded -= OnSceneLoadedGM;
    }

    private void OnSceneLoadedGM(Scene scene, LoadSceneMode mode)
    {
        // 씬에 있는 버튼 다시 찾고 이벤트 등록
        Debug.Log("OnSceneLoaded GM occurred");
        
        // 회원가입 씬에서만 토큰 상태 확인
        if (scene.name.Contains("Signup") || scene.name.Contains("4."))
        {
            TokenManager.LogTokenStatus();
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
        TokenManager.LogTokenStatus();
    }
    
    
    /// <summary>
    /// publicId 조회 (로그인 연계: 파일에서 로드 → PIN 검증 → 로그인)
    /// </summary>
    public string GetPublicId()
    {
        // 1순위: 현재 세션의 userPublicId (로그인 완료된 상태)
        if (!string.IsNullOrEmpty(userPublicId))
        {
            Debug.Log($"[GameManager] ✅ 현재 로그인된 사용자 publicId: {userPublicId}");
            return userPublicId;
        }
        
        // 2순위: 회원가입 진행 중인 경우 SignupService 사용
        if (SignupService.Instance != null && !string.IsNullOrEmpty(SignupService.Instance.userPublicId))
        {
            Debug.Log($"[GameManager] ✅ 회원가입 중 SignupService publicId 사용: {SignupService.Instance.userPublicId}");
            return SignupService.Instance.userPublicId;
        }
        
        // 3순위: 로그인을 위해 파일에서 publicId 로드 (PIN 검증은 별도로)
        string filePublicId = LoadPublicIdFromFile();
        if (!string.IsNullOrEmpty(filePublicId))
        {
            Debug.Log($"[GameManager] ✅ 로그인용 파일에서 publicId 로드: {filePublicId}");
            return filePublicId;
        }
        
        // 모든 방법 실패: 회원가입 필요
        Debug.LogWarning("[GameManager] 🔒 publicId를 찾을 수 없습니다. 회원가입을 먼저 진행해주세요");
        return null;
    }
    
    /// <summary>
    /// 로그인 시 현재 사용자 publicId 설정 (금융 앱 보안: 매번 PIN 로그인 필요)
    /// Scene2 진입 전에 호출하여 게임 기능들이 올바른 사용자 ID 사용하도록 함
    /// </summary>
    public void SetCurrentUserPublicId(string publicId)
    {
        if (string.IsNullOrEmpty(publicId))
        {
            Debug.LogWarning("[GameManager] userPublicId 설정 실패: publicId가 비어있음");
            return;
        }

        string previousId = userPublicId;
        userPublicId = publicId;
        
        Debug.Log($"[GameManager] 🔄 사용자 ID 설정 완료:");
        Debug.Log($"  이전 ID: {previousId}");
        Debug.Log($"  새 ID: {userPublicId}");
        Debug.Log($"  → 이제 게임 기능들이 로그인된 사용자 ID로 API 호출 가능");
        
        // 금융 앱 보안: 로그인 시에는 publicId를 영구 저장하지 않음 (매번 PIN 로그인 필요)
        // 저장 로직은 다른 용도(회원가입 등)에서 사용 가능하도록 유지
        Debug.Log("[GameManager] 🔒 금융 앱 보안 정책: 로그인 시 publicId 영구 저장 안함");
    }
    
    /// <summary>
    /// 로그아웃 시 사용자 데이터 초기화 (금융 앱 보안)
    /// </summary>
    public void ClearCurrentUser()
    {
        userPublicId = "";
        Debug.Log("[GameManager] 🔒 현재 사용자 데이터 초기화 완료");
    }
    
    /// <summary>
    /// 파일에서 publicId 로드 (단순 텍스트) - 정적 메서드
    /// </summary>
    public static string LoadPublicIdFromFile()
    {
        try
        {
            if (!File.Exists(PublicIdPath))
            {
                Debug.Log("[GameManager] device.publicid 파일이 존재하지 않음");
                return "";
            }
            
            string publicId = File.ReadAllText(PublicIdPath).Trim();
            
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
    
    /// <summary>
    /// 키 파일 존재 여부 확인 (회원가입 완료 여부 판단용)
    /// </summary>
    public static bool HasValidKeyFiles()
    {
        try
        {
            string privateKeyPath = Path.Combine(KeyDir, "device.key.pem");
            string publicKeyPath = Path.Combine(KeyDir, "device.pub.pem");
            
            bool hasPrivateKey = File.Exists(privateKeyPath);
            bool hasPublicKey = File.Exists(publicKeyPath);
            
            Debug.Log($"[GameManager] 키 파일 검증:");
            Debug.Log($"[GameManager] - 개인키: {privateKeyPath} -> {hasPrivateKey}");
            Debug.Log($"[GameManager] - 공개키: {publicKeyPath} -> {hasPublicKey}");
            
            return hasPrivateKey && hasPublicKey;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[GameManager] 키 파일 검증 실패: {ex.Message}");
            return false;
        }
    }
    
}
