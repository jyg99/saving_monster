using UnityEngine;
using UnityEngine.UIElements;
using System.Collections;

/// <summary>
/// SmsForm 화면의 SMS 인증 검증 로직
/// AppRouter의 logicClassNames에서 사용
/// </summary>
public class SmsFormController : MonoBehaviour
{
    private UIDocument doc;
    private VisualElement root;
    private TextField verificationCodeField;
    private Button nextBtn;
    private Button resendBtn;
    private Label remindText;

    // 타이머 관련
    private Coroutine timerCoroutine;
    private int remainingTime = 300; // 5분

    void OnEnable()
    {
        Debug.Log("🔐 [SmsFormController] 시작!");

        doc = GetComponent<UIDocument>();
        if (doc == null)
        {
            Debug.LogError("❌ [SmsFormController] UIDocument를 찾을 수 없습니다!");
            return;
        }

        SetupSmsVerification();
        StartTimer();
    }

    void OnDisable()
    {
        StopTimer();
    }

    void SetupSmsVerification()
    {
        root = doc.rootVisualElement;
        
        // UI 요소 찾기
        verificationCodeField = root.Q<TextField>("VerificationCodeField");
        nextBtn = root.Q<Button>("NextBtn");
        resendBtn = root.Q<Button>("ResendBtn");
        remindText = root.Q<Label>(className: "remind-text");

        Debug.Log($"📋 [SmsFormController] UI 요소 상태:");
        Debug.Log($"  - verificationCodeField: {verificationCodeField != null}");
        Debug.Log($"  - nextBtn: {nextBtn != null}");
        Debug.Log($"  - resendBtn: {resendBtn != null}");
        Debug.Log($"  - remindText: {remindText != null}");

        // NextBtn에 검증 로직 추가
        if (nextBtn != null)
        {
            nextBtn.clicked += ValidateAndProceed;
            Debug.Log("✅ [SmsFormController] SMS 검증 로직 연결 완료");
        }

        // 재전송 버튼 이벤트
        if (resendBtn != null)
        {
            resendBtn.clicked += OnResendButtonClicked;
            Debug.Log("✅ [SmsFormController] 재전송 버튼 이벤트 연결 완료");
        }

        // 인증코드 필드 숫자만 허용
        if (verificationCodeField != null)
        {
            verificationCodeField.RegisterValueChangedCallback(OnSmsCodeFieldChanged);
        }
    }

    void ValidateAndProceed()
    {
        Debug.Log("🔐 [SmsFormController] SMS 코드 검증 시작");

        string code = verificationCodeField?.value?.Trim() ?? "";
        Debug.Log($"🔐 입력된 인증코드: '{code}'");

        // 입력 검증
        if (string.IsNullOrEmpty(code))
        {
            Debug.LogWarning("⚠️ 인증코드가 비어있습니다.");
            ShowValidationError("인증번호를 입력해주세요.");
            return;
        }

        if (code.Length != 6)
        {
            Debug.LogWarning($"⚠️ 잘못된 인증코드 길이: {code.Length}");
            ShowValidationError("인증번호는 6자리입니다.");
            return;
        }

        // 검증 통과 - SMS 인증 요청
        Debug.Log("✅ [SmsFormController] 코드 형식 검증 통과, 서버 인증 시작");
        VerifySmsCode(code);
    }

    void VerifySmsCode(string code)
    {
        // UI 상태 변경
        if (nextBtn != null)
        {
            nextBtn.SetEnabled(false);
            nextBtn.text = "인증 중...";
        }

        // SMS 인증코드 검증
        Debug.Log("🔐 SMS 인증코드 서버 검증 시작...");
        SignupService.Instance.VerifySmsCode(code, (success, message) =>
        {
            Debug.Log($"🔐 SMS 인증 결과: success={success}, message='{message}'");

            // UI 상태 복원
            if (nextBtn != null)
            {
                nextBtn.SetEnabled(true);
                nextBtn.text = "확인";
            }

            if (success)
            {
                Debug.Log("✅ SMS 인증 성공! 다음 화면으로 이동");
                ShowMessage(message, true);
                StopTimer();
                
                // 수동으로 다음 화면 이동
                var appRouter = FindObjectOfType<AppRouter>();
                if (appRouter != null)
                {
                    appRouter.Navigate("PinForm");
                    Debug.Log($"[SmsFormController] PinForm으로 이동 완료");
                }
                else
                {
                    Debug.LogError($"[SmsFormController] AppRouter를 찾을 수 없습니다!");
                }
            }
            else
            {
                Debug.LogError($"❌ SMS 인증 실패: {message}");
                ShowValidationError(message);
                // 실패 시 현재 화면에 머물도록 함
            }
        });
    }

    void OnResendButtonClicked()
    {
        Debug.Log("🔄 [SmsFormController] 재전송 버튼 클릭됨!");

        if (SignupService.Instance == null)
        {
            Debug.LogError("❌ SignupService.Instance가 null입니다!");
            return;
        }

        string currentPhone = SignupService.Instance.currentPhone;
        Debug.Log($"📱 재전송할 전화번호: {currentPhone}");

        if (string.IsNullOrEmpty(currentPhone))
        {
            Debug.LogError("⚠️ 현재 전화번호가 비어있습니다!");
            ShowValidationError("전화번호가 설정되지 않았습니다.");
            return;
        }

        // UI 상태 변경
        if (resendBtn != null)
        {
            resendBtn.SetEnabled(false);
            resendBtn.text = "발송 중...";
        }

        // SMS 재전송
        Debug.Log("📤 SMS 재전송 요청 시작...");
        SignupService.Instance.RequestSmsVerification(currentPhone, (success, message) =>
        {
            Debug.Log($"📥 SMS 재전송 결과: success={success}, message='{message}'");

            // UI 상태 복원
            if (resendBtn != null)
            {
                resendBtn.SetEnabled(true);
                resendBtn.text = "재전송";
            }

            if (success)
            {
                ShowMessage(message, true);
                ResetTimer();
                Debug.Log("✅ SMS 재전송 성공, 타이머 리셋 완료");
            }
            else
            {
                ShowValidationError($"재전송 실패: {message}");
                Debug.LogError($"❌ SMS 재전송 실패: {message}");
            }
        });
    }

    void OnSmsCodeFieldChanged(ChangeEvent<string> evt)
    {
        string numbersOnly = "";
        foreach (char c in evt.newValue)
        {
            if (char.IsDigit(c) && numbersOnly.Length < 6)
            {
                numbersOnly += c;
            }
        }
        if (numbersOnly != evt.newValue)
        {
            verificationCodeField.SetValueWithoutNotify(numbersOnly);
        }
    }

    // 타이머 관련
    void StartTimer()
    {
        remainingTime = 300; // 5분
        if (timerCoroutine != null)
            StopCoroutine(timerCoroutine);
        timerCoroutine = StartCoroutine(UpdateTimer());
        Debug.Log("⏰ [SmsFormController] 타이머 시작");
    }

    void ResetTimer()
    {
        StartTimer();
        Debug.Log("🔄 [SmsFormController] 타이머 리셋");
    }

    void StopTimer()
    {
        if (timerCoroutine != null)
        {
            StopCoroutine(timerCoroutine);
            timerCoroutine = null;
            Debug.Log("⏹️ [SmsFormController] 타이머 정지");
        }
    }

    IEnumerator UpdateTimer()
    {
        while (remainingTime > 0)
        {
            UpdateTimerDisplay();
            yield return new WaitForSeconds(1f);
            remainingTime--;
        }

        UpdateTimerDisplay();
        Debug.LogWarning("⏰ [SmsFormController] 인증시간 만료");
        ShowValidationError("인증시간이 만료되었습니다. 재전송을 눌러주세요.");
    }

    void UpdateTimerDisplay()
    {
        if (remindText != null)
        {
            int minutes = remainingTime / 60;
            int seconds = remainingTime % 60;
            remindText.text = $"{minutes:D2}:{seconds:D2} 내로 인증해주세요.\n문자를 받지 못했을 경우 재전송 버튼을 눌러주세요.";
        }
    }

    void ShowValidationError(string message)
    {
        Debug.LogWarning($"⚠️ [SmsFormController] 검증 오류: {message}");
        // TODO: 실제 UI 에러 메시지 표시
    }

    void ShowMessage(string message, bool isSuccess)
    {
        Debug.Log($"💬 [SmsFormController] {(isSuccess ? "성공" : "오류")}: {message}");
        // TODO: 실제 UI 메시지 표시
    }
}
