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
        UserInfo,       // 1단계: 이름, 전화번호 입력 (SignupForm)
        SmsVerification, // 2단계: SMS 인증 (SmsForm)
        PinSetup,       // 3단계: PIN 설정 (PinForm)
        AccountSetup,   // 4단계: 계좌 설정 (AccountForm)
        CardSelect,     // 5단계: 카드 선택
        IncomeSelect,   // 6단계: 수입 선택
        Complete        // 완료
    }

    public SignupStep currentStep = SignupStep.UserInfo;
    public string currentPhone = "";
    public string currentName = "";
    public string userPublicId = "";

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// SMS 인증번호 요청
    /// </summary>
    public void RequestSmsVerification(string phone, Action<bool, string> callback)
    {
        var requestData = new SmsRequestData(phone, "signup");
        string jsonData = JsonUtility.ToJson(requestData);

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
                        currentPhone = phone;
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

        var verifyData = new SmsVerifyData(currentPhone, code);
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
            if (success)
            {
                try
                {
                    var registerResponse = JsonUtility.FromJson<UserRegisterResponse>(response);
                    if (registerResponse.statusCode == 200 || registerResponse.statusCode == 201)
                    {
                        // 서버에서 받은 publicId 저장
                        if (registerResponse.data != null && !string.IsNullOrEmpty(registerResponse.data.publicId))
                        {
                            userPublicId = registerResponse.data.publicId;
                            Debug.Log($"[SignupService] userPublicId 저장됨: {userPublicId}");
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
                currentStep = SignupStep.CardSelect;
                break;
            case SignupStep.CardSelect:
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
    /// 사용자 정보 설정
    /// </summary>
    public void SetUserInfo(string name, string phone)
    {
        currentName = name;
        currentPhone = phone;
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