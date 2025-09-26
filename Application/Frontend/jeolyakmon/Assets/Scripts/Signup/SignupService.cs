using Firebase;
using Firebase.Auth;
using Firebase.Extensions;
using System;
using System.Collections;
using UnityEngine;
using System.Text;
using System.Security.Cryptography;

public class SignupService : MonoBehaviour
{
    public static SignupService Instance { get; private set; }

    [Header("SMS 인증 설정")]
    public string smsRequestEndpoint = "auth/sms/request";
    public string smsVerifyEndpoint = "auth/sms/verify-firebase";
    
    [Header("사용자 등록 설정")]
    public string userRegisterEndpoint = "users";

    [Serializable] class VerifyFirebaseTokenRequest { public string idToken; public VerifyFirebaseTokenRequest(string t){ idToken = t; } }

    public enum SignupStep
    {
        TermsAgreement, // 0단계: 약관 동의 (TermsAgreement)
        UserInfo,       // 1단계: 이름, 전화번호 입력 (SignupForm)
        SmsVerification, // 2단계: SMS 인증 (SmsForm)
        PinSetup,       // 3단계: PIN 설정 (PinForm)
        AccountSetup,   // 4단계: 계좌 설정 (AccountForm)
        IncomeSelect,   // 5단계: 수입 선택
        Complete        // 완료
    }

    public SignupStep currentStep = SignupStep.TermsAgreement;
    public string currentPhone = "";
    public string currentName = "";
    public string userPublicId = "";
    public bool termsAgreed = false;

    void Awake()
    {

        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // 앱 시작 시 저장된 PublicId 로드
            LoadSavedPublicId();
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    



// 클래스 필드(중복 호출/쿨다운 가드)
    private bool _smsReqInFlight = false;
[SerializeField] private float _resendCooldownSeconds = 60f;  // 재전송 쿨다운(초)
private float _nextAllowedAt = 0f;

private bool CanSendNow()
{
    return Time.realtimeSinceStartup >= _nextAllowedAt;
}
private void ArmCooldown(float seconds)
{
    _nextAllowedAt = Time.realtimeSinceStartup + seconds;
}

    // 에러 메시지 → 사용자 안내로 매핑
    private string MapPhoneAuthError(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "인증 요청에 실패했습니다. 잠시 후 다시 시도해 주세요.";

        string s = raw.ToLowerInvariant();

        if (s.Contains("billing_not_enabled")) // 17499
            return "프로젝트에 결제가 연결되지 않아 문자 전송이 차단되었습니다. Billing 연결 및 reCAPTCHA Enterprise 키를 설정해 주세요.";

        if (s.Contains("blocked all requests") || s.Contains("unusual activity") || s.Contains("17010"))
            return "해당 기기에서 비정상 활동이 감지되어 일시적으로 차단되었습니다. 잠시 후 다시 시도하거나, 다른 기기/네트워크/번호를 사용하세요.";

        if (s.Contains("invalid phone number"))
            return "전화번호 형식이 올바르지 않습니다. 국가코드를 포함한 E.164 형식(+8210…)으로 입력해 주세요.";

        if (s.Contains("captcha") || s.Contains("recaptcha"))
            return "자동 봇 방지 검증에 실패했습니다. 네트워크 상태를 확인하고 다시 시도해 주세요.";

        if (s.Contains("too many requests") || s.Contains("quota"))
            return "요청이 너무 많습니다. 잠시 후 다시 시도해 주세요.";

        if (s.Contains("not authorized"))
            return "앱 패키지명 또는 SHA 지문이 일치하지 않습니다. Firebase 콘솔 설정을 확인하세요.";

        return "인증 요청 실패: " + raw;
    }



public static class AndroidCertLogger
{
#if UNITY_ANDROID && !UNITY_EDITOR
    public static void LogAppSignature()
    {
        try
        {
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var pm = activity.Call<AndroidJavaObject>("getPackageManager"))
            using (var pkgInfo = pm.Call<AndroidJavaObject>(
                "getPackageInfo",
                activity.Call<string>("getPackageName"),
                0x00008000 /* PackageManager.GET_SIGNING_CERTIFICATES */))
            {
                var signingInfo = pkgInfo.Get<AndroidJavaObject>("signingInfo");
                AndroidJavaObject[] sigs = signingInfo.Call<bool>("hasMultipleSigners")
                    ? signingInfo.Call<AndroidJavaObject[]>("getApkContentsSigners")
                    : signingInfo.Call<AndroidJavaObject[]>("getSigningCertificateHistory");

                foreach (var sig in sigs)
                {
                    byte[] cert = sig.Call<byte[]>("toByteArray");
                    string ShaHex(byte[] b)
                        => System.BitConverter.ToString(b).Replace("-", ":");

                    using (var sha1 = SHA1.Create())
                    using (var sha256 = SHA256.Create())
                    {
                        Debug.Log($"[APP SIGN] SHA-1   = {ShaHex(sha1.ComputeHash(cert))}");
                        Debug.Log($"[APP SIGN] SHA-256 = {ShaHex(sha256.ComputeHash(cert))}");
                    }
                }
            }
            Debug.Log($"[APP SIGN] package = {Application.identifier}");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[APP SIGN] read failed: " + e);
        }
    }
#else
    public static void LogAppSignature() { Debug.Log("[APP SIGN] editor"); }
#endif
}

    /// <summary>
    /// 저장된 PublicId 로드 (로직은 유지하되 금융 앱에서는 사용 안함)
    /// </summary>
    void LoadSavedPublicId()
    {
        string savedPublicId = GameManager.LoadPublicIdFromFile();
        if (!string.IsNullOrEmpty(savedPublicId))
        {
            // 금융 앱 보안: 파일에서 로드해도 userPublicId에 설정하지 않음
            Debug.Log($"[SignupService] 파일에 저장된 publicId 발견: {savedPublicId} (금융 앱 보안으로 인해 사용 안함)");
        }
        else
        {
            Debug.Log("[SignupService] 저장된 PublicId가 없습니다.");
        }
    }

    /// <summary>
    /// SMS 인증번호 요청
    /// </summary>
    public void RequestSmsVerification(string phone, Action<bool, string> callback)
    {



        // TEST
        var app = Firebase.FirebaseApp.DefaultInstance;
        var opt = app.Options;
        Debug.Log($"[FirebaseApp] projectId={opt.ProjectId}, appId={opt.AppId}, package={Application.identifier}");

        // TEST

        // 에디터/데스크톱에서 호출 방지 (실기기 전용)
        if (!Application.isMobilePlatform)
        {
            callback?.Invoke(false, "휴대폰에서만 전화번호 인증이 가능합니다.");
            return;
        }






        // 쿨다운/중복요청 가드
        if (!CanSendNow())
        {
            int left = Mathf.CeilToInt(_nextAllowedAt - Time.realtimeSinceStartup);
            callback?.Invoke(false, $"잠시 후 다시 시도해 주세요. ({left}초 남음)");
            return;
        }
        if (_smsReqInFlight)
        {
            callback?.Invoke(false, "이미 인증 요청을 처리 중입니다.");
            return;
        }


        string normalizedPhone = ToE164KR(phone);
        Debug.Log($"[SignupService] 원본 '{phone}' -> 정규화 '{normalizedPhone}' (목적: signup)");

        if (this == null || !this.gameObject.activeInHierarchy)
        {
            callback?.Invoke(false, "서비스가 비활성화되어 있습니다.");
            return;
        }

        void SendSmsViaFirebase()
        {
            var auth = FirebaseAuth.DefaultInstance;
            var provider = PhoneAuthProvider.GetInstance(auth);

            bool dispatched = false;             // 콜백 1회 보장
            uint timeoutMs = 100_000;             // 60초 (밀리초, uint)

            // ✅ 새 방식: 옵션 객체 사용
            var options = new Firebase.Auth.PhoneAuthOptions
            {
                PhoneNumber = normalizedPhone,
                TimeoutInMilliseconds = timeoutMs
            };
            // 재전송 시에만 PhoneAuthSession.ResendToken 넣기
            if (PhoneAuthSession.ResendToken != null)
            {
                options.ForceResendingToken = PhoneAuthSession.ResendToken;
            }


            Debug.Log("[SignupService] Firebase PhoneAuth: 코드 전송 요청…");

            _smsReqInFlight = true;          // in-flight 플래그 ON
            ArmCooldown(_resendCooldownSeconds); // 쿨다운 시작


            provider.VerifyPhoneNumber(
                options,
                verificationCompleted: (credential) =>
                {
                    // 일부 안드로이드 기기에서 자동 인증(코드 입력 없이)
                    PhoneAuthSession.AutoCredential = credential;
                    PhoneAuthSession.PhoneE164 = normalizedPhone;

                    if (!dispatched)
                    {
                        dispatched = true;
                        currentPhone = normalizedPhone;
                        currentStep = SignupStep.SmsVerification;
                        callback?.Invoke(true, "자동 인증 자격증명 확보됨. 인증 단계로 이동하세요.");
                    }
                    Debug.Log("[SignupService] verificationCompleted: AutoCredential 확보");
                    _smsReqInFlight = false;
                },
                verificationFailed: (error) =>
                {
                    string friendly = MapPhoneAuthError(error);

                    if (!dispatched)
                    {
                        dispatched = true;
                        callback?.Invoke(false, friendly);
                    }
                    Debug.LogWarning($"[SignupService] verificationFailed: {error}");
                    _smsReqInFlight = false;
                },
                codeSent: (verificationId, forceResendToken) =>
                {
                    PhoneAuthSession.VerificationId = verificationId;
                    PhoneAuthSession.PhoneE164 = normalizedPhone;
                    PhoneAuthSession.ResendToken = forceResendToken; // ← 재전송 위해 보관

                    if (!dispatched)
                    {
                        dispatched = true;
                        currentPhone = normalizedPhone;
                        currentStep = SignupStep.SmsVerification;
                        callback?.Invoke(true, "인증코드 전송 완료. 문자 메시지를 확인하세요.");
                    }
                    Debug.Log($"[SignupService] codeSent: vid={verificationId}, resendToken saved");
                    _smsReqInFlight = false;
                },
                codeAutoRetrievalTimeOut: (verificationId) =>
                {
                    // 자동 검색 타임아웃 → 수동 코드 입력으로 진행 가능
                    PhoneAuthSession.VerificationId = verificationId;
                    PhoneAuthSession.PhoneE164 = normalizedPhone;
                    Debug.Log("[SignupService] codeAutoRetrievalTimeOut (수동 입력으로 진행 가능)");
                }
            );
        }



        // Firebase 초기화 보장
        if (FirebaseApp.DefaultInstance == null || FirebaseAuth.DefaultInstance == null)
        {
            Debug.Log("[SignupService] Firebase 초기화 중…");
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                if (task.Exception != null)
                {
                    callback?.Invoke(false, "Firebase 초기화 실패: " + task.Exception.Message);
                    return;
                }
                SendSmsViaFirebase();
            });
        }
        else
        {
            SendSmsViaFirebase();
        }
    }



private static string ToE164KR(string raw)
{
    if (string.IsNullOrWhiteSpace(raw)) return raw;

    // 공백/하이픈 제거
    string trimmed = raw.Trim().Replace(" ", "").Replace("-", "");

    // 이미 +로 시작하면 그대로 반환
    if (trimmed.StartsWith("+")) return trimmed;

    // 숫자만 추출 (LINQ 없이)
    var sb = new StringBuilder(trimmed.Length);
    for (int i = 0; i < trimmed.Length; i++)
    {
        char c = trimmed[i];
        if (char.IsDigit(c)) sb.Append(c);
    }
    string digits = sb.ToString();
    if (digits.Length == 0) return trimmed;

    // 규칙 적용
    if (digits.StartsWith("82")) return "+" + digits; // 이미 국가코드 82
    if (digits[0] == '0') digits = digits.Substring(1); // 선두 0 제거
    return "+82" + digits;
}



    /// <summary>
    /// SMS 인증코드 검증
    /// </summary>
    public void VerifySmsCode(string code, Action<bool, string> callback)
    {
        // 0) 사전 체크: verificationId 또는 AutoCredential 필요
        if (string.IsNullOrEmpty(PhoneAuthSession.VerificationId) && PhoneAuthSession.AutoCredential == null)
        {
            callback?.Invoke(false, "먼저 인증코드를 전송하세요.");
            return;
        }
        if (string.IsNullOrEmpty(code) && PhoneAuthSession.AutoCredential == null)
        {
            callback?.Invoke(false, "인증코드를 입력하세요.");
            return;
        }

        // (선택) 기존 로직 유지: currentPhone 설정 여부 확인
        if (string.IsNullOrEmpty(currentPhone))
        {
            callback?.Invoke(false, "전화번호가 설정되지 않았습니다.");
            return;
        }

        void DoVerify()
        {
            var auth = FirebaseAuth.DefaultInstance;
            var provider = PhoneAuthProvider.GetInstance(auth);

            // 1) Credential 만들기 (자동인증 있으면 그걸 우선 사용)
            Credential credential = PhoneAuthSession.AutoCredential ??
                                provider.GetCredential(PhoneAuthSession.VerificationId, code);

            // 2) 코드 검증(=임시 로그인)
            auth.SignInWithCredentialAsync(credential).ContinueWithOnMainThread(signInTask =>
            {
                if (signInTask.IsFaulted || signInTask.IsCanceled)
                {
                    callback?.Invoke(false, "코드 검증 실패");
                    return;
                }

                var user = signInTask.Result;

                // 3) Firebase ID 토큰 발급
                user.TokenAsync(true).ContinueWithOnMainThread(tokenTask =>
                {
                    if (tokenTask.IsFaulted || tokenTask.IsCanceled)
                    {
                        callback?.Invoke(false, "토큰 발급 실패");
                        return;
                    }

                    string idToken = tokenTask.Result;
                    string jsonData = JsonUtility.ToJson(new VerifyFirebaseTokenRequest(idToken));

                    // 4) 서버에 토큰 검증 요청 (※ smsVerifyEndpoint를 /api/auth/verify-firebase 로 매핑하세요)
                    StartCoroutine(ApiHelper.PostRequest(smsVerifyEndpoint, jsonData, (response, success) =>
                    {
                        // 검증 끝났으니 세션/임시값 정리(성공/실패 관계없이 정리해도 무방)
                        FirebaseAuth.DefaultInstance.SignOut();
                        PhoneAuthSession.Clear();

                        if (!success)
                        {
                            callback?.Invoke(false, "네트워크 오류: " + response);
                            return;
                        }

                        try
                        {
                            // 기존 SimpleResponseData { bool success; string message; } 그대로 사용
                            var responseData = JsonUtility.FromJson<SimpleResponseData>(response);
                            if (responseData.success)
                            {
                                // 5) 기존 플로우 유지: 검증 성공 → 회원가입 진행 → PIN 설정 단계
                                RegisterUser((regSuccess, regMessage) =>
                                {
                                    if (regSuccess)
                                    {
                                        currentStep = SignupStep.PinSetup;
                                        callback?.Invoke(true, "회원가입이 완료되었습니다.");
                                    }
                                    else
                                    {
                                        callback?.Invoke(false, regMessage);
                                    }
                                });
                            }
                            else
                            {
                                callback?.Invoke(false, responseData.message);
                            }
                        }
                        catch (Exception e)
                        {
                            callback?.Invoke(false, "응답 데이터 파싱 오류: " + e.Message);
                        }
                    }));
                });
            });
        }

        // 5) Firebase 초기화 보장
        if (FirebaseApp.DefaultInstance == null || FirebaseAuth.DefaultInstance == null)
        {
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(depTask =>
            {
                if (depTask.Exception != null)
                {
                    callback?.Invoke(false, "Firebase 초기화 실패: " + depTask.Exception.Message);
                    return;
                }
                DoVerify();
            });
        }
        else
        {
            DoVerify();
        }
    }
    /// <summary>
    /// 사용자 등록 (SMS 인증 완료 후)
    /// </summary>
    public void RegisterUser(Action<bool, string> callback)
    {
        if (string.IsNullOrEmpty(currentName) || string.IsNullOrEmpty(currentPhone))
        {
            callback?.Invoke(false, "이름과 전화번호가 설정되지 않았습니다.");
            return;
        }

        var registerData = new UserRegisterData(currentName, currentPhone);
        string jsonData = JsonUtility.ToJson(registerData);

        StartCoroutine(ApiHelper.PostRequest(userRegisterEndpoint, jsonData, (response, success) =>
        {
            Debug.Log($"[SignupService] 사용자 등록 응답 수신: success={success}");
            Debug.Log($"[SignupService] 응답 내용: {response}");
            
            if (success)
            {
                try
                {
                    var registerResponse = JsonUtility.FromJson<UserRegisterResponse>(response);
                    Debug.Log($"[SignupService] 파싱된 응답: statusCode={registerResponse?.statusCode}, data={registerResponse?.data != null}");
                    
                    if (registerResponse.statusCode == 200 || registerResponse.statusCode == 201)
                    {
                        // 서버에서 받은 publicId 저장
                        if (registerResponse.data != null && !string.IsNullOrEmpty(registerResponse.data.publicId))
                        {
                            userPublicId = registerResponse.data.publicId;
                            Debug.Log($"[SignupService] ✅ userPublicId 저장됨: {userPublicId}");
                            
                            // 기기에 영구 저장
                            GameManager.SavePublicIdToFile(userPublicId);
                        }
                        else
                        {
                            Debug.LogWarning($"[SignupService] ⚠️ publicId가 응답에 없음! data={registerResponse.data?.publicId}");
                            // 폴백: GameManager의 userPublicId 사용
                            userPublicId = GameManager.instance?.userPublicId ?? "fallback-id";
                            Debug.Log($"[SignupService] 폴백 사용: {userPublicId}");
                            
                            // 폴백 값도 저장
                            GameManager.SavePublicIdToFile(userPublicId);
                        }
                        callback?.Invoke(true, registerResponse.message ?? "회원가입이 완료되었습니다.");
                    }
                    else
                    {
                        callback?.Invoke(false, registerResponse.message ?? "사용자 등록에 실패했습니다.");
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[SignupService] JSON 파싱 실패: {e.Message}");
                    Debug.LogError($"[SignupService] 원본 응답: {response}");
                    callback?.Invoke(false, "응답 데이터 파싱 오류: " + e.Message);
                }
            }
            else
            {
                callback?.Invoke(false, "네트워크 오류: " + response);
            }
        }));
    }

    /// <summary>
    /// 다음 단계로 진행
    /// </summary>
    public void ProceedToNextStep()
    {
        switch (currentStep)
        {
            case SignupStep.TermsAgreement:
                currentStep = SignupStep.UserInfo;
                break;
            case SignupStep.UserInfo:
                currentStep = SignupStep.SmsVerification;
                break;
            case SignupStep.SmsVerification:
                currentStep = SignupStep.PinSetup;
                break;
            case SignupStep.PinSetup:
                currentStep = SignupStep.AccountSetup;
                break;
            case SignupStep.AccountSetup:
                currentStep = SignupStep.IncomeSelect;
                break;
            case SignupStep.IncomeSelect:
                currentStep = SignupStep.Complete;
                break;
        }
    }

    /// <summary>
    /// 가입 단계 초기화
    /// </summary>
    public void ResetSignup()
    {
        currentStep = SignupStep.UserInfo;
        currentPhone = "";
        currentName = "";
        userPublicId = "";
    }
    
    /// <summary>
    /// 로그아웃 - 로컬 저장된 데이터 초기화
    /// </summary>
    public void Logout()
    {
        ResetSignup();
        // publicId 파일 삭제 (ClearUserData 대체)
        try
        {
            string publicIdPath = System.IO.Path.Combine(Application.persistentDataPath, "keys", "device.publicid");
            if (System.IO.File.Exists(publicIdPath))
            {
                System.IO.File.Delete(publicIdPath);
                Debug.Log("[SignupService] PublicId 파일 삭제됨");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[SignupService] PublicId 파일 삭제 실패: {ex.Message}");
        }
        Debug.Log("[SignupService] 로그아웃 완료 - 로컬 데이터 삭제됨");
    }
    
    /// <summary>
    /// 현재 사용자 등록 상태 확인
    /// </summary>
    /// <returns>등록된 사용자인지 여부</returns>
    public bool IsUserRegistered()
    {
        // 금융 앱 보안: 현재 세션의 userPublicId만으로 등록 상태 판단
        return !string.IsNullOrEmpty(userPublicId);
    }
    
    /// <summary>
    /// 저장소 상태 디버그 출력
    /// </summary>
    public void LogStorageStatus()
    {
        string filePublicId = GameManager.LoadPublicIdFromFile();
        Debug.Log($"[SignupService] 파일 publicId: '{filePublicId}' (금융 앱에서는 사용 안함)");
        Debug.Log($"[SignupService] 현재 userPublicId: '{userPublicId}'");
        Debug.Log($"[SignupService] 등록 상태: {IsUserRegistered()}");
    }

    /// <summary>
    /// 사용자 정보 설정
    /// </summary>
    public void SetUserInfo(string name, string phone)
    {
        currentName = name;
        currentPhone = phone;
    }

    /// <summary>
    /// 약관 동의 상태 설정
    /// </summary>
    public void SetTermsAgreed(bool agreed)
    {
        termsAgreed = agreed;
        Debug.Log($"[SignupService] 약관 동의 상태: {termsAgreed}");
    }

    /// <summary>
    /// 약관 동의 상태 확인
    /// </summary>
    public bool IsTermsAgreed()
    {
        return termsAgreed;
    }

    /// <summary>
    /// 회원가입 데이터 초기화
    /// </summary>
    public void ResetSignupData()
    {
        currentStep = SignupStep.TermsAgreement;
        currentPhone = "";
        currentName = "";
        userPublicId = "";
        termsAgreed = false;
    }
}

// SMS 요청을 위한 데이터 클래스
[System.Serializable]
public class SmsRequestData
{
    public string phone;
    public string purpose;

    public SmsRequestData(string phone, string purpose)
    {
        this.phone = phone;
        this.purpose = purpose;
    }
}

// SMS 인증을 위한 데이터 클래스
[System.Serializable]
public class SmsVerifyData
{
    public string phone;
    public string code;

    public SmsVerifyData(string phone, string code)
    {
        this.phone = phone;
        this.code = code;
    }
}

// 사용자 등록을 위한 데이터 클래스
[System.Serializable]
public class UserRegisterData
{
    public string name;
    public string phone;

    public UserRegisterData(string name, string phone)
    {
        this.name = name;
        this.phone = phone;
    }
}

// 사용자 등록 응답 데이터 클래스 (실제 백엔드 구조에 맞춤)
[System.Serializable]
public class UserRegisterResponse
{
    public int statusCode;
    public string message;
    public UserRegisterResponseData data;
}

[System.Serializable]
public class UserRegisterResponseData
{
    public string publicId;
}

// 서버 응답 데이터 클래스
[System.Serializable]
public class SimpleResponseData
{
    public bool success;
    public string message;
}