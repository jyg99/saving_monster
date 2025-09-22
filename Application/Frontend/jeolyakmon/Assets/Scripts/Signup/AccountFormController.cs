using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Networking;
using System.Collections;

/// <summary>
/// AccountForm 화면의 계좌번호 입력 및 검증 로직
/// AppRouter의 logicClassNames에서 사용
/// </summary>
public class AccountFormController : MonoBehaviour
{
    private UIDocument doc;
    private VisualElement root;
    private TextField accountField;
    private Button nextBtn;

    void OnEnable()
    {
        Debug.Log("[AccountFormController] 🟢 OnEnable 호출됨!");
        
        doc = GetComponent<UIDocument>();
        if (doc == null)
        {
            Debug.LogError("[AccountFormController] UIDocument를 찾을 수 없습니다!");
            return;
        }

        SetupUI();
    }
    
    void Awake()
    {
        Debug.Log("[AccountFormController] 🟢 Awake 호출됨!");
    }
    
    void Start()
    {
        Debug.Log("[AccountFormController] 🟢 Start 호출됨!");
    }

    void OnDisable()
    {
        // 이벤트 정리
        if (nextBtn != null)
        {
            nextBtn.clicked -= ValidateAndProceed;
        }
        if (accountField != null)
        {
            accountField.UnregisterValueChangedCallback(OnAccountFieldChanged);
        }
    }

    void SetupUI()
    {
        root = doc.rootVisualElement;
        
        // UI 요소 찾기
        accountField = root.Q<TextField>("AccountField");
        nextBtn = root.Q<Button>("NextBtn");

        Debug.Log($"[AccountFormController] UI 요소 확인:");
        Debug.Log($"  - accountField: {accountField != null}");
        Debug.Log($"  - nextBtn: {nextBtn != null}");

        if (nextBtn != null)
        {
            // AppRouter의 기본 이벤트보다 먼저 실행되도록 추가
            nextBtn.clicked += ValidateAndProceed;
            Debug.Log("[AccountFormController] 검증 이벤트 등록됨");
        }

        // 계좌번호 포맷팅 (숫자만 허용)
        if (accountField != null)
        {
            accountField.RegisterValueChangedCallback(OnAccountFieldChanged);
        }
    }

    void ValidateAndProceed()
    {
        string accountNo = accountField?.value?.Trim() ?? "";
        
        Debug.Log($"[AccountFormController] 계좌번호 검증 시작: '{accountNo}'");

        // 입력 검증
        if (string.IsNullOrEmpty(accountNo))
        {
            ShowValidationError("계좌번호를 입력해주세요.");
            return;
        }

        if (!IsValidAccountNumber(accountNo))
        {
            ShowValidationError("올바른 계좌번호 형식이 아닙니다.");
            return;
        }

        // 검증 통과 - 서버에서 계좌 존재 여부 확인
        Debug.Log($"[AccountFormController] 계좌번호 형식 검증 통과: {accountNo}");
        
        // 계좌 존재 여부 확인
        StartCoroutine(CheckAccountExists(accountNo));
    }

    IEnumerator CheckAccountExists(string accountNo)
    {
        Debug.Log($"[AccountFormController] 서버에서 계좌 존재 여부 확인 시작: {accountNo}");
        
        // UI 상태 변경 (로딩 표시)
        if (nextBtn != null)
        {
            nextBtn.SetEnabled(false);
            nextBtn.text = "확인 중...";
        }

        // 계좌 존재 여부 확인을 위해 1원 인증 시작 API 호출
        string publicId = GameManager.instance?.GetPublicId() ?? "01K5RAMQMC51KTG4BACNRXVCDR";
        string baseUrl = GameManager.instance?.baseUrl ?? "https://j13c106.p.ssafy.io/api/";
        string endpoint = "kyc/one-won/start";
        string fullUrl = baseUrl.TrimEnd('/') + "/" + endpoint;
        
        string requestBody = $"{{\"publicId\":\"{publicId}\",\"accountNo\":\"{accountNo}\"}}";
        
        Debug.Log($"[AccountFormController] 계좌 확인 요청: {fullUrl}");
        Debug.Log($"[AccountFormController] 요청 데이터: {requestBody}");

        using (UnityWebRequest webRequest = new UnityWebRequest(fullUrl, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(requestBody);
            webRequest.uploadHandler = new UploadHandlerRaw(bodyRaw);
            webRequest.downloadHandler = new DownloadHandlerBuffer();
            webRequest.SetRequestHeader("Content-Type", "application/json");
            webRequest.SetRequestHeader("Accept", "application/json");

            yield return webRequest.SendWebRequest();

            // UI 상태 복원
            if (nextBtn != null)
            {
                nextBtn.SetEnabled(true);
                nextBtn.text = "다음";
            }

            if (webRequest.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"[AccountFormController] ✅ 계좌 존재 확인됨: {accountNo}");
                
                // 계좌번호 저장
                AccountDataManager.SetAccountNumber(accountNo);
                ShowMessage("계좌번호가 확인되었습니다.", true);
                
                // 다음 화면으로 이동
                var appRouter = FindObjectOfType<AppRouter>();
                if (appRouter != null)
                {
                    appRouter.Navigate("AccountVerForm");
                    Debug.Log($"[AccountFormController] AccountVerForm으로 이동 완료");
                }
                else
                {
                    Debug.LogError($"[AccountFormController] AppRouter를 찾을 수 없습니다!");
                }
            }
            else
            {
                string errorBody = webRequest.downloadHandler?.text ?? "응답 없음";
                Debug.LogError($"[AccountFormController] ❌ 계좌 확인 실패: {webRequest.responseCode} {webRequest.error}");
                Debug.LogError($"[AccountFormController] 서버 응답: {errorBody}");
                
                // 계좌번호가 존재하지 않거나 오류 발생
                if ((int)webRequest.responseCode == 400 || (int)webRequest.responseCode == 404 || (int)webRequest.responseCode == 500)
                {
                    ShowValidationError("존재하지 않는 계좌번호입니다. 계좌번호를 다시 확인해주세요.");
                }
                else
                {
                    ShowValidationError("계좌 확인 중 오류가 발생했습니다. 다시 시도해주세요.");
                }
            }
        }
    }

    void OnAccountFieldChanged(ChangeEvent<string> evt)
    {
        // 숫자와 하이픈만 허용
        string cleaned = System.Text.RegularExpressions.Regex.Replace(evt.newValue, @"[^0-9\-]", "");
        
        if (cleaned != evt.newValue)
        {
            accountField.SetValueWithoutNotify(cleaned);
        }
    }

    bool IsValidAccountNumber(string accountNo)
    {
        // 계좌번호 검증 로직
        string cleaned = accountNo.Replace("-", "");
        
        // 10~16자리 숫자 (일반적인 계좌번호 범위)
        return cleaned.Length >= 10 && cleaned.Length <= 16 && System.Text.RegularExpressions.Regex.IsMatch(cleaned, @"^\d+$");
    }

    void ShowValidationError(string message)
    {
        Debug.LogWarning($"[AccountFormController] ⚠️ {message}");
        // TODO: UI에 에러 메시지 표시
    }

    void ShowMessage(string message, bool isSuccess)
    {
        Debug.Log($"[AccountFormController] ✅ {message}");
        // TODO: UI에 성공 메시지 표시
    }
}

/// <summary>
/// 계좌 데이터를 화면 간에 전달하기 위한 정적 클래스
/// </summary>
public static class AccountDataManager
{
    private static string currentAccountNumber = "";
    
    public static void SetAccountNumber(string accountNo)
    {
        currentAccountNumber = accountNo;
        Debug.Log($"[AccountDataManager] 계좌번호 저장: {accountNo}");
    }
    
    public static string GetAccountNumber()
    {
        Debug.Log($"[AccountDataManager] 계좌번호 로드: {currentAccountNumber}");
        return currentAccountNumber;
    }
    
    public static void Clear()
    {
        currentAccountNumber = "";
        Debug.Log("[AccountDataManager] 계좌번호 초기화");
    }
}
