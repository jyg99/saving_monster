using System;
using System.Collections;
using UnityEngine;

public class SignupService : MonoBehaviour
{
    public static SignupService Instance { get; private set; }

    [Header("SMS 인증 설정")]
    public string smsRequestEndpoint = "auth/sms/request";
    public string smsVerifyEndpoint = "auth/sms/verify";
    
    [Header("사용자 등록 설정")]
    public string userRegisterEndpoint = "users";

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
        // 전화번호 정규화 (하이픈, 공백 제거)
        string normalizedPhone = phone.Replace("-", "").Replace(" ", "").Trim();
        
        var requestData = new SmsRequestData(normalizedPhone, "signup");
        string jsonData = JsonUtility.ToJson(requestData);
        
        Debug.Log($"[SignupService] SMS 요청 데이터: {jsonData}");
        Debug.Log($"[SignupService] 원본 전화번호: '{phone}' -> 정규화: '{normalizedPhone}'");
        Debug.Log($"[SignupService] 목적: 'signup'");
        Debug.Log($"[SignupService] 엔드포인트: {smsRequestEndpoint}");

        if (this == null || !this.gameObject.activeInHierarchy)
        {
            callback?.Invoke(false, "서비스가 비활성화되어 있습니다.");
            return;
        }

        StartCoroutine(ApiHelper.PostRequest(smsRequestEndpoint, jsonData, (response, success) =>
        {
            if (success)
            {
                try
                {
                    var responseData = JsonUtility.FromJson<SimpleResponseData>(response);
                    if (responseData.success)
                    {
                        currentPhone = normalizedPhone;  // 정규화된 전화번호 저장
                        currentStep = SignupStep.SmsVerification;
                        callback?.Invoke(true, responseData.message);
                    }
                    else
                    {
                        callback?.Invoke(false, responseData.message);
                    }
                }
                catch (System.Exception e)
                {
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
    /// SMS 인증코드 검증
    /// </summary>
    public void VerifySmsCode(string code, Action<bool, string> callback)
    {
        if (string.IsNullOrEmpty(currentPhone))
        {
            callback?.Invoke(false, "전화번호가 설정되지 않았습니다.");
            return;
        }

        // 전화번호 정규화 (하이픈, 공백 제거)
        string normalizedPhone = currentPhone.Replace("-", "").Replace(" ", "").Trim();
        var verifyData = new SmsVerifyData(normalizedPhone, code);
        string jsonData = JsonUtility.ToJson(verifyData);

        StartCoroutine(ApiHelper.PostRequest(smsVerifyEndpoint, jsonData, (response, success) =>
        {
            if (success)
            {
                try
                {
                    var responseData = JsonUtility.FromJson<SimpleResponseData>(response);
                    if (responseData.success)
                    {
                        // SMS 인증 성공 후 자동으로 사용자 등록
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
                catch (System.Exception e)
                {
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