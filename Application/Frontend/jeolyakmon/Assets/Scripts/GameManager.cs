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
    
    
    // 금융 앱 보안: publicId 파일 저장 기능 제거됨
    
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
    /// publicId 조회 (금융 앱 보안: 매번 PIN 로그인 필요)
    /// 로그인된 사용자의 publicId만 반환, 영구 저장된 ID는 사용 안함
    /// </summary>
    public string GetPublicId()
    {
        // 금융 앱 보안: 현재 세션의 userPublicId만 사용
        if (!string.IsNullOrEmpty(userPublicId))
        {
            Debug.Log($"[GameManager] 현재 로그인된 사용자 publicId: {userPublicId}");
            return userPublicId;
        }
        
        // 회원가입 진행 중인 경우만 SignupService 사용
        if (SignupService.Instance != null && !string.IsNullOrEmpty(SignupService.Instance.userPublicId))
        {
            Debug.Log($"[GameManager] 회원가입 중 SignupService publicId 사용: {SignupService.Instance.userPublicId}");
            return SignupService.Instance.userPublicId;
        }
        
        // 로그인되지 않은 경우 null 반환 (PIN 로그인 필요)
        Debug.LogWarning("[GameManager] 🔒 로그인이 필요합니다. PIN 번호로 로그인해주세요");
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
        
        // 금융 앱 보안: publicId를 영구 저장하지 않음 (매번 PIN 로그인 필요)
        Debug.Log("[GameManager] 🔒 금융 앱 보안 정책: publicId 영구 저장 안함");
    }
    
    /// <summary>
    /// 로그아웃 시 사용자 데이터 초기화 (금융 앱 보안)
    /// </summary>
    public void ClearCurrentUser()
    {
        userPublicId = "";
        Debug.Log("[GameManager] 🔒 현재 사용자 데이터 초기화 완료");
    }
    
    // 금융 앱 보안 정책: publicId 영구 저장 기능 제거됨
    // 매번 PIN 로그인을 통해서만 사용자 인증
    
}
