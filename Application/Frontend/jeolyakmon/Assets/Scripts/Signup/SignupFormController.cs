using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// SignupForm 화면의 SMS 인증 로직
/// AppRouter의 logicClassNames에서 사용
/// </summary>
public class SignupFormController : MonoBehaviour, IScreenValidator
{
    private UIDocument doc;
    private VisualElement root;
    private TextField nameField;
    private TextField phoneField;
    private Button nextBtn;

    void OnEnable()
    {
        doc = GetComponent<UIDocument>();
        if (doc == null)
        {
            Debug.LogError("SignupFormController: UIDocument를 찾을 수 없습니다!");
            return;
        }

        InitializeServices();
        SetupFormValidation();
    }

    void InitializeServices()
    {
        // SignupService 초기화
        if (SignupService.Instance == null)
        {
            GameObject serviceObj = new GameObject("SignupService");
            serviceObj.AddComponent<SignupService>();
        }

        // GameManager 확인
        if (GameManager.instance == null)
        {
            GameObject gmObj = new GameObject("GameManager");
            gmObj.AddComponent<GameManager>();
        }
    }

    void SetupFormValidation()
    {
        root = doc.rootVisualElement;
        
        // UI 요소 찾기
        nameField = root.Q<TextField>("NameField");
        phoneField = root.Q<TextField>("PhoneField");
        nextBtn = root.Q<Button>("NextBtn");

        // NextBtn은 AppRouter에서 처리됨
        Debug.Log("[SignupFormController] NextBtn은 AppRouter에서 처리됨");

        // 전화번호 포맷팅
        if (phoneField != null)
        {
            phoneField.RegisterValueChangedCallback(OnPhoneFieldChanged);
        }
    }

    // IScreenValidator 구현
    public void StartValidation(System.Action<bool, string> callback)
    {
        ValidateAndProceed(callback);
    }

    void ValidateAndProceed(System.Action<bool, string> callback = null)
    {
        string name = nameField?.value?.Trim() ?? "";
        string phone = phoneField?.value?.Trim() ?? "";

        // 입력 검증
        if (string.IsNullOrEmpty(name))
        {
            ShowValidationError("이름을 입력해주세요.");
            callback?.Invoke(false, "이름을 입력해주세요.");
            return;
        }

        if (string.IsNullOrEmpty(phone))
        {
            ShowValidationError("전화번호를 입력해주세요.");
            callback?.Invoke(false, "전화번호를 입력해주세요.");
            return;
        }

        if (!IsValidPhoneNumber(phone))
        {
            string formattedPhone = FormatPhoneNumber(phone);
            ShowValidationError($"올바른 전화번호 형식이 아닙니다. 입력: {formattedPhone}");
            callback?.Invoke(false, "올바른 전화번호 형식이 아닙니다.");
            return;
        }

        // 검증 통과 - SMS 요청
        RequestSmsVerification(name, phone, callback);
    }

    void RequestSmsVerification(string name, string phone, System.Action<bool, string> callback = null)
    {
        // 사용자 정보 저장
        SignupService.Instance.SetUserInfo(name, phone);

        // UI 상태 변경
        if (nextBtn != null)
        {
            nextBtn.SetEnabled(false);
            nextBtn.text = "요청 중...";
        }

        // SMS 인증번호 요청
        SignupService.Instance.RequestSmsVerification(phone, (success, message) =>
        {
            // UI 상태 복원
            if (nextBtn != null)
            {
                nextBtn.SetEnabled(true);
                nextBtn.text = "다음";
            }

            if (success)
            {
                ShowMessage(message, true);
                Debug.Log($"[SignupFormController] SMS 요청 성공, AppRouter로 성공 콜백 전달");
                // AppRouter로 성공 결과 전달
                callback?.Invoke(true, message);
            }
            else
            {
                ShowValidationError(message);
                Debug.LogError($"[SignupFormController] SMS 요청 실패: {message}");
                // AppRouter로 실패 결과 전달
                callback?.Invoke(false, message);
            }
        });
    }

    void OnPhoneFieldChanged(ChangeEvent<string> evt)
    {
        // 간단한 접근: 숫자만 허용, 실시간 포맷팅 제거
        string cleaned = System.Text.RegularExpressions.Regex.Replace(evt.newValue, @"[^0-9]", "");
        
        // 최대 11자리까지만 허용
        if (cleaned.Length > 11)
        {
            cleaned = cleaned.Substring(0, 11);
        }
        
        // 숫자만 필드에 표시 (포맷팅 없음)
        if (phoneField.value != cleaned)
        {
            phoneField.SetValueWithoutNotify(cleaned);
        }
    }

    bool IsValidPhoneNumber(string phone)
    {
        // 이미 숫자만 들어있다고 가정 (OnPhoneFieldChanged에서 처리됨)
        return phone.Length >= 10 && phone.Length <= 11 && phone.StartsWith("0");
    }

    string FormatPhoneNumber(string phone)
    {
        // 이미 숫자만 정리된 상태라고 가정
        string cleaned = phone;
        Debug.Log($"[포맷팅 디버그] 입력: '{cleaned}' (길이: {cleaned.Length})");
        
        string result;
        
        // 점진적 포맷팅 - 사용자가 입력하는 대로 실시간 포맷
        if (cleaned.Length <= 3)
        {
            result = cleaned;
        }
        else if (cleaned.Length <= 7)
        {
            result = $"{cleaned.Substring(0, 3)}-{cleaned.Substring(3)}";
        }
        else if (cleaned.Length == 10)
        {
            // 010-123-4567 형태 (10자리)
            result = $"{cleaned.Substring(0, 3)}-{cleaned.Substring(3, 3)}-{cleaned.Substring(6, 4)}";
        }
        else if (cleaned.Length == 11)
        {
            // 010-1234-5678 형태 (11자리)
            string part1 = cleaned.Substring(0, 3);   // 010
            string part2 = cleaned.Substring(3, 4);   // 1234
            string part3 = cleaned.Substring(7, 4);   // 5678
            Debug.Log($"[포맷팅 디버그 11자리] part1: '{part1}', part2: '{part2}', part3: '{part3}'");
            result = $"{part1}-{part2}-{part3}";
        }
        else
        {
            result = cleaned;
        }
        
        Debug.Log($"[포맷팅 디버그] 결과: '{result}'");
        return result;
    }

    void ShowValidationError(string message)
    {
        Debug.LogWarning("SignupFormController: " + message);
    }

    void ShowMessage(string message, bool isSuccess)
    {
        Debug.Log("SignupFormController: " + message);
    }
}
