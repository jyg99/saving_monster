using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// SignupForm 화면의 SMS 인증 로직
/// AppRouter의 logicClassNames에서 사용
/// </summary>
public class SignupFormController : MonoBehaviour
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

        if (nextBtn != null)
        {
            // 기존 이벤트 위에 검증 로직 추가
            nextBtn.clicked += ValidateAndProceed;
        }

        // 전화번호 포맷팅
        if (phoneField != null)
        {
            phoneField.RegisterValueChangedCallback(OnPhoneFieldChanged);
        }
    }

    void ValidateAndProceed()
    {
        string name = nameField?.value?.Trim() ?? "";
        string phone = phoneField?.value?.Trim() ?? "";

        // 입력 검증
        if (string.IsNullOrEmpty(name))
        {
            ShowValidationError("이름을 입력해주세요.");
            return;
        }

        if (string.IsNullOrEmpty(phone))
        {
            ShowValidationError("전화번호를 입력해주세요.");
            return;
        }

        if (!IsValidPhoneNumber(phone))
        {
            ShowValidationError("올바른 전화번호 형식이 아닙니다.");
            return;
        }

        // 검증 통과 - SMS 요청
        RequestSmsVerification(name, phone);
    }

    void RequestSmsVerification(string name, string phone)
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
                // AppRouter가 자동으로 다음 화면으로 이동함
            }
            else
            {
                ShowValidationError(message);
            }
        });
    }

    void OnPhoneFieldChanged(ChangeEvent<string> evt)
    {
        string cleaned = evt.newValue.Replace("-", "").Replace(" ", "");
        if (cleaned.Length <= 11)
        {
            phoneField.SetValueWithoutNotify(FormatPhoneNumber(cleaned));
        }
    }

    bool IsValidPhoneNumber(string phone)
    {
        string cleaned = phone.Replace("-", "").Replace(" ", "");
        return cleaned.Length >= 10 && cleaned.Length <= 11 && cleaned.StartsWith("0");
    }

    string FormatPhoneNumber(string phone)
    {
        string cleaned = phone.Replace("-", "").Replace(" ", "");
        
        if (cleaned.Length == 11)
        {
            return $"{cleaned.Substring(0, 3)}-{cleaned.Substring(3, 4)}-{cleaned.Substring(7, 4)}";
        }
        else if (cleaned.Length == 10)
        {
            return $"{cleaned.Substring(0, 3)}-{cleaned.Substring(3, 3)}-{cleaned.Substring(6, 4)}";
        }
        return phone;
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
