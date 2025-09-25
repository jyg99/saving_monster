using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;

/// <summary>
/// 약관 동의 페이지 컨트롤러
/// 회원가입 첫 단계에서 사용
/// </summary>
public class TermsAgreementController : MonoBehaviour, IScreenValidator
{
    private UIDocument doc;
    private VisualElement root;
    
    // 개별 약관 체크박스들
    private Toggle serviceTermsToggle;
    private Toggle personalInfoToggle;
    private Toggle financialInfoToggle;
    private Toggle thirdPartyToggle;
    
    // 전체 동의 체크박스
    private Toggle allAgreeToggle;
    
    // 다음 버튼
    private Button nextBtn;
    
    // 개별 약관 토글 리스트 (관리 편의성)
    private List<Toggle> individualToggles;

    void OnEnable()
    {
        doc = GetComponent<UIDocument>();
        if (doc == null)
        {
            Debug.LogError("TermsAgreementController: UIDocument를 찾을 수 없습니다!");
            return;
        }

        InitializeServices();
        SetupUI();
    }

    void OnDisable()
    {
        // 이벤트 해제
        if (allAgreeToggle != null)
        {
            allAgreeToggle.UnregisterValueChangedCallback(OnAllAgreeChanged);
        }
        
        if (individualToggles != null)
        {
            foreach (var toggle in individualToggles)
            {
                if (toggle != null)
                {
                    toggle.UnregisterValueChangedCallback(OnIndividualToggleChanged);
                }
            }
        }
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

    void SetupUI()
    {
        root = doc.rootVisualElement;
        
        // UI 요소 찾기
        serviceTermsToggle = root.Q<Toggle>("ServiceTermsToggle");
        personalInfoToggle = root.Q<Toggle>("PersonalInfoToggle");
        financialInfoToggle = root.Q<Toggle>("FinancialInfoToggle");
        thirdPartyToggle = root.Q<Toggle>("ThirdPartyToggle");
        allAgreeToggle = root.Q<Toggle>("AllAgreeToggle");
        nextBtn = root.Q<Button>("NextBtn");

        // 개별 토글 리스트 초기화
        individualToggles = new List<Toggle>
        {
            serviceTermsToggle,
            personalInfoToggle,
            financialInfoToggle,
            thirdPartyToggle
        };

        // 디버깅: 각 토글이 제대로 찾아졌는지 확인
        Debug.Log($"[TermsAgreementController] serviceTermsToggle: {(serviceTermsToggle != null ? "찾음" : "null")}");
        Debug.Log($"[TermsAgreementController] personalInfoToggle: {(personalInfoToggle != null ? "찾음" : "null")}");
        Debug.Log($"[TermsAgreementController] financialInfoToggle: {(financialInfoToggle != null ? "찾음" : "null")}");
        Debug.Log($"[TermsAgreementController] thirdPartyToggle: {(thirdPartyToggle != null ? "찾음" : "null")}");
        Debug.Log($"[TermsAgreementController] allAgreeToggle: {(allAgreeToggle != null ? "찾음" : "null")}");

        // 이벤트 등록
        if (allAgreeToggle != null)
        {
            allAgreeToggle.RegisterValueChangedCallback(OnAllAgreeChanged);
        }

        foreach (var toggle in individualToggles)
        {
            if (toggle != null)
            {
                toggle.RegisterValueChangedCallback(OnIndividualToggleChanged);
            }
        }

        // 초기 버튼 상태 설정
        UpdateButtonState();

        Debug.Log("[TermsAgreementController] UI 초기화 완료");
    }

    // IScreenValidator 구현
    public void StartValidation(System.Action<bool, string> callback)
    {
        ValidateAndProceed(callback);
    }

    void ValidateAndProceed(System.Action<bool, string> callback = null)
    {
        if (!AllTermsAgreed())
        {
            ShowValidationError("모든 약관에 동의해야 다음 단계로 진행할 수 있습니다.");
            callback?.Invoke(false, "모든 약관에 동의해주세요.");
            return;
        }

        // 약관 동의 상태 저장
        SaveAgreementStatus();
        
        // SignupService 다음 단계로 진행
        if (SignupService.Instance != null)
        {
            SignupService.Instance.ProceedToNextStep();
        }

        Debug.Log("[TermsAgreementController] 모든 약관 동의 완료, 다음 단계로 진행");
        callback?.Invoke(true, "약관 동의 완료");
    }

    void OnAllAgreeChanged(ChangeEvent<bool> evt)
    {
        Debug.Log($"[TermsAgreementController] 전체 동의 상태 변경: {evt.newValue}");
        Debug.Log($"[TermsAgreementController] individualToggles 개수: {individualToggles?.Count ?? 0}");
        
        // 전체 동의 상태에 따라 개별 토글들 설정
        if (individualToggles != null)
        {
            for (int i = 0; i < individualToggles.Count; i++)
            {
                var toggle = individualToggles[i];
                if (toggle != null)
                {
                    Debug.Log($"[TermsAgreementController] 토글 {i} 설정 전 값: {toggle.value} -> 설정할 값: {evt.newValue}");
                    
                    // 개별 토글 이벤트를 일시적으로 해제하여 무한 루프 방지
                    toggle.UnregisterValueChangedCallback(OnIndividualToggleChanged);
                    toggle.value = evt.newValue;
                    toggle.RegisterValueChangedCallback(OnIndividualToggleChanged);
                    
                    Debug.Log($"[TermsAgreementController] 토글 {i} 설정 후 값: {toggle.value}");
                }
                else
                {
                    Debug.LogWarning($"[TermsAgreementController] 토글 {i}이 null입니다!");
                }
            }
        }

        UpdateButtonState();
    }

    void OnIndividualToggleChanged(ChangeEvent<bool> evt)
    {
        Debug.Log($"[TermsAgreementController] 개별 약관 상태 변경");
        
        // 모든 개별 토글이 체크되었는지 확인
        bool allIndividualChecked = AllTermsAgreed();
        
        // 전체 동의 토글 상태 업데이트 (이벤트 발생 없이)
        if (allAgreeToggle != null)
        {
            allAgreeToggle.UnregisterValueChangedCallback(OnAllAgreeChanged);
            allAgreeToggle.value = allIndividualChecked;
            allAgreeToggle.RegisterValueChangedCallback(OnAllAgreeChanged);
        }

        UpdateButtonState();
    }

    bool AllTermsAgreed()
    {
        foreach (var toggle in individualToggles)
        {
            if (toggle == null || !toggle.value)
            {
                return false;
            }
        }
        return true;
    }

    void UpdateButtonState()
    {
        if (nextBtn != null)
        {
            bool canProceed = AllTermsAgreed();
            nextBtn.SetEnabled(canProceed);
            
            // 버튼 스타일 변경 (선택사항)
            if (canProceed)
            {
                nextBtn.RemoveFromClassList("btn-disabled");
            }
            else
            {
                nextBtn.AddToClassList("btn-disabled");
            }
        }
    }

    void SaveAgreementStatus()
    {
        // 약관 동의 상태를 저장
        Debug.Log("[TermsAgreementController] 약관 동의 상태 저장됨");
        
        if (SignupService.Instance != null)
        {
            SignupService.Instance.SetTermsAgreed(true);
        }
    }

    void ShowValidationError(string message)
    {
        Debug.LogWarning("TermsAgreementController: " + message);
        // TODO: 실제 UI에서 에러 메시지 표시
    }
}
