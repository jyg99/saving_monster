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
            TokenManager.LogTokenStatus();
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
        
        // 모든 방법이 실패한 경우 null 반환 (로그인 필요)
        Debug.LogWarning("[GameManager] publicId를 찾을 수 없습니다. 로그인이 필요합니다");
        return null;
    }
    
    /// <summary>
    /// 로그인/회원가입 시 현재 사용자 publicId 설정 및 UUID 업데이트
    /// Scene2 진입 전에 호출하여 게임 기능들이 올바른 사용자 ID 사용하도록 함
    /// </summary>
    public void SetCurrentUserPublicId(string publicId)
    {
        if (string.IsNullOrEmpty(publicId))
        {
            Debug.LogWarning("[GameManager] UUID 업데이트 실패: publicId가 비어있음");
            return;
        }

        string previousUuid = uuid;
        uuid = publicId;
        currentUserPublicId = publicId;
        
        Debug.Log($"[GameManager] 🔄 UUID 업데이트 완료:");
        Debug.Log($"  이전 UUID: {previousUuid}");
        Debug.Log($"  새 UUID: {uuid}");
        Debug.Log($"  → 이제 게임 기능들이 실제 사용자 ID로 API 호출 가능");

        // publicId를 파일에도 저장하여 영구 보존
        SavePublicIdToFile(publicId);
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
    
}
