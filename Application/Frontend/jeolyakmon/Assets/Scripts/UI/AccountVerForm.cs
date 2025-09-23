// Assets/Scripts/UI/AccountVerForm.cs
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

public class AccountVerForm : MonoBehaviour, IScreenValidator
{
    [Header("API")]
    [SerializeField] private string startApiUrl = "http://J13C106.p.ssafy.io:8080/api/kyc/one-won/start";
    [SerializeField] private string verifyApiUrl = "http://J13C106.p.ssafy.io:8080/api/kyc/one-won/verify";
    [SerializeField] private int requestTimeoutSec = 10;
    // [SerializeField] private string bearerToken = ""; // 필요 시 토큰 세팅 (현재 미사용)
    
    [Header("Runtime Data")]
    private string currentPublicId = "";
    private string currentAccountNo = "";
    private string receivedAuthCode = ""; // start API에서 받은 authCode
    
    // 중복 호출 방지 플래그
    private bool startRequested = false;
    private bool uiSetupDone = false;
    private bool navigatedToPin = false; // 성공 시 1회만 PinForm으로 이동
    
    // UI 참조
    private UIDocument doc;
    private TextField pinHidden;

    void OnEnable()
    {
        Debug.Log("🔥🔥🔥 [CRITICAL] AccountVerForm OnEnable 호출됨!");
        
        // 데이터 초기화
        InitializeData();
        
        // 1원 인증 시작
        if (!startRequested)
        {
            startRequested = true;
            StartCoroutine(PostStartKyc(currentPublicId, currentAccountNo));
        }
        
        // UI 버튼 이벤트 연결
        if (!uiSetupDone)
        {
            SetupUI();
            uiSetupDone = true;
        }
    }
    
    void InitializeData()
    {
        // AccountDataManager에서 계좌번호 가져오기
        currentAccountNo = AccountDataManager.GetAccountNumber();
        
        // SignupService에서 publicId 가져오기
        if (SignupService.Instance != null && !string.IsNullOrEmpty(SignupService.Instance.userPublicId))
        {
            currentPublicId = SignupService.Instance.userPublicId;
        }
        else
        {
            // 폴백: GameManager에서 가져오기
            currentPublicId = GameManager.instance?.GetPublicId();
            if (string.IsNullOrEmpty(currentPublicId))
            {
                Debug.LogError("[AccountVerForm] publicId를 가져올 수 없습니다");
                Debug.LogWarning("[AccountVerForm] 사용자 안내: 로그인 후 다시 시도해주세요");
                // TODO: 사용자에게 오류 메시지 표시 UI 추가 필요
                return;
            }
        }
        
        Debug.Log($"[AccountVerForm] 초기화된 데이터:");
        Debug.Log($"  - currentPublicId: {currentPublicId}");
        Debug.Log($"  - currentAccountNo: {currentAccountNo}");
        
        // 계좌번호가 없으면 오류
        if (string.IsNullOrEmpty(currentAccountNo))
        {
            Debug.LogError("[AccountVerForm] ❌ 계좌번호가 설정되지 않았습니다!");
            currentAccountNo = "9991157739764190"; // 임시 폴백값
            Debug.LogWarning($"[AccountVerForm] 폴백 계좌번호 사용: {currentAccountNo}");
        }
    }
    
    void SetupUI()
    {
        doc = GetComponent<UIDocument>();
        if (doc == null) return;
        
        var root = doc.rootVisualElement;
        var nextBtn = root.Q<Button>("NextBtn");
        pinHidden = root.Q<TextField>("PinHidden");
        Debug.Log($"[AccountVerForm] UI wired: PinHidden={(pinHidden!=null)}");
        
        // NextBtn은 AppRouter에서 처리됨
        Debug.Log("[AccountVerForm] NextBtn은 AppRouter에서 처리됨");
    }

    // IScreenValidator 구현
    public void StartValidation(System.Action<bool, string> callback)
    {
        string authCode = pinHidden?.value?.Trim() ?? "";
        
        Debug.Log($"[AccountVerForm] 1원 인증 검증 시작: '{authCode}'");

        // ✅ 조건 1: 인증코드 입력 필수
        if (string.IsNullOrEmpty(authCode))
        {
            Debug.LogWarning("[AccountVerForm] 1원 인증 코드를 입력해주세요.");
            callback(false, "1원 인증 코드를 입력해주세요.");
            return;
        }

        // ✅ 조건 2: 인증코드 형식 검증 (숫자만)
        bool isDigits = true;
        for (int i = 0; i < authCode.Length; i++) 
        {
            if (!char.IsDigit(authCode[i])) 
            { 
                isDigits = false; 
                break; 
            }
        }
        
        if (!isDigits)
        {
            Debug.LogWarning("[AccountVerForm] 1원 인증 코드는 숫자만 입력해주세요.");
            callback(false, "1원 인증 코드는 숫자만 입력해주세요.");
            return;
        }

        // ✅ 조건 3: 서버 인증 성공
        Debug.Log("[AccountVerForm] 인증코드 형식 검증 통과 - 서버 인증 시작");
        VerifyAccountWithCallback(authCode, callback);
    }

    void VerifyAccountWithCallback(string authCode, System.Action<bool, string> callback)
    {
        Debug.Log($"[AccountVerForm] 콜백 버전 인증 시작: '{authCode}'");
        
        if (string.IsNullOrEmpty(authCode))
        {
            Debug.LogError("[AccountVerForm] authCode가 없습니다.");
            callback(false, "인증 코드가 없습니다.");
            return;
        }
        
        Debug.Log("[AccountVerForm] PostVerifyKycWithCallback 코루틴 시작");
        StartCoroutine(PostVerifyKycWithCallback(currentPublicId, currentAccountNo, authCode, callback));
    }

    IEnumerator PostVerifyKycWithCallback(string publicId, string accountNo, string authCode, System.Action<bool, string> callback)
    {
        Debug.Log($"[AccountVerForm] 콜백 버전 PostVerifyKyc 시작: publicId='{publicId}', accountNo='{accountNo}', authCode='{authCode}'");
        
        if (string.IsNullOrWhiteSpace(verifyApiUrl))
        {
            Debug.LogError("[AccountVerForm] verifyApiUrl이 비어있음!");
            callback(false, "API URL이 설정되지 않았습니다.");
            yield break;
        }

        // baseUrl을 기준으로 최종 URL을 구성한다
        string baseUrl = GameManager.instance?.baseUrl ?? "http://J13C106.p.ssafy.io:8080/api/";
        string endpointVerify = verifyApiUrl;
        try
        {
            int idx = verifyApiUrl.IndexOf("/api/", System.StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                endpointVerify = verifyApiUrl.Substring(idx + 5);
            }
            else if (verifyApiUrl.StartsWith("http", System.StringComparison.OrdinalIgnoreCase))
            {
                var uri = new System.Uri(verifyApiUrl);
                endpointVerify = uri.AbsolutePath.TrimStart('/');
            }
            else
            {
                endpointVerify = verifyApiUrl.TrimStart('/');
            }
        }
        catch { endpointVerify = verifyApiUrl.TrimStart('/'); }

        string fullVerifyUrl = baseUrl.TrimEnd('/') + "/" + endpointVerify;

        // 요청 바디
        string body = "{\"publicId\":\"" + Escape(publicId) + "\",\"accountNo\":\"" + Escape(accountNo) + "\",\"authCode\":\"" + Escape(authCode) + "\"}";
        Debug.Log($"[AccountVerForm] 콜백 버전 요청 바디: {body}");

        using (var req = new UnityWebRequest(fullVerifyUrl, "POST"))
        {
            var bodyRaw = Encoding.UTF8.GetBytes(body);
            req.uploadHandler   = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Accept", "application/json");
            req.timeout = Mathf.Max(1, requestTimeoutSec);

            Debug.Log($"[AccountVerForm] 콜백 버전 계좌 인증 검증 요청 시작: {fullVerifyUrl}");

            yield return req.SendWebRequest();
            
            var rawVerifyBody = req.downloadHandler != null ? req.downloadHandler.text : null;
            Debug.Log($"[AccountVerForm] 콜백 버전 응답: {rawVerifyBody}");

#if UNITY_2020_2_OR_NEWER
            bool hasError = req.result != UnityWebRequest.Result.Success;
#else
            bool hasError = req.isNetworkError || req.isHttpError;
#endif
            if (hasError)
            {
                string errorMsg = $"계좌 인증 실패: {req.error}";
                Debug.LogError($"[AccountVerForm] {errorMsg}");
                callback(false, errorMsg);
                yield break;
            }

            var responseText = rawVerifyBody;
            Debug.Log($"[AccountVerForm] 콜백 버전 계좌 인증 검증 응답: {responseText}");

            // 응답 파싱 (1) 기존 형태(statusCode/message) 시도
            bool parsed = false;
            try
            {
                var verifyResponse = JsonUtility.FromJson<AccountVerifyResponse>(responseText);
                if (verifyResponse != null && (verifyResponse.statusCode == 200 || verifyResponse.statusCode == 201))
                {
                    Debug.Log($"[AccountVerForm] ✅ 콜백 버전 Verify 성공(statusCode): {verifyResponse.statusCode}");
                    callback(true, "계좌 인증 완료");
                    parsed = true;
                }
            }
            catch {}

            // 응답 파싱 (2) SUCCESS 포맷(status/transactionUniqueNo/accountNo)
            if (!parsed)
            {
                try
                {
                    var basic = JsonUtility.FromJson<VerifySuccessBasic>(responseText);
                    if (basic != null && string.Equals(basic.status, "SUCCESS", System.StringComparison.OrdinalIgnoreCase))
                    {
                        Debug.Log($"[AccountVerForm] ✅ 콜백 버전 Verify 성공(status): {basic.status}");
                        callback(true, "계좌 인증 완료");
                        parsed = true;
                    }
                }
                catch {}
            }

            if (!parsed)
            {
                Debug.LogWarning("[AccountVerForm] ⚠️ 콜백 버전 Verify 응답 형식을 인식하지 못했습니다.");
                callback(false, "서버 응답을 해석할 수 없습니다.");
            }
        }
    }

    IEnumerator PostStartKyc(string publicId, string accountNo)
    {
        if (string.IsNullOrWhiteSpace(startApiUrl))
        {
            Debug.LogError("[AccountVerForm] startApiUrl is empty");
            yield break;
        }

        // baseUrl을 기준으로 최종 URL을 구성한다
        string baseUrl = GameManager.instance?.baseUrl ?? "http://J13C106.p.ssafy.io:8080/api/";
        string endpointStart = startApiUrl;
        try
        {
            int idx = startApiUrl.IndexOf("/api/", System.StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                endpointStart = startApiUrl.Substring(idx + 5);
            }
            else if (startApiUrl.StartsWith("http", System.StringComparison.OrdinalIgnoreCase))
            {
                var uri = new System.Uri(startApiUrl);
                endpointStart = uri.AbsolutePath.TrimStart('/');
            }
            else
            {
                endpointStart = startApiUrl.TrimStart('/');
            }
        }
        catch { endpointStart = startApiUrl.TrimStart('/'); }

        string fullStartUrl = baseUrl.TrimEnd('/') + "/" + endpointStart;

        // 요청 바디
        // {
        //   "publicId" : "01K5EH84AHVD08NADY6F5DP11T",
        //   "accountNo" : "9991157739764190"
        // }
        string body = "{\"publicId\":\"" + Escape(publicId) + "\",\"accountNo\":\"" + Escape(accountNo) + "\"}";
        // 상세 로깅: 전송 값과 길이, 트림 비교
        var dbgPub = publicId ?? ""; var dbgAcc = accountNo ?? "";
        Debug.Log($"[AccountVerForm] START fields: publicId='" + dbgPub + "' (len=" + dbgPub.Length + ")");
        Debug.Log($"[AccountVerForm] START fields: accountNo='" + dbgAcc + "' (len=" + dbgAcc.Length + ")");

        using (var req = new UnityWebRequest(fullStartUrl, "POST"))
        {
            var bodyRaw = Encoding.UTF8.GetBytes(body);
            req.uploadHandler   = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Accept", "application/json");
            // Authorization 헤더 제거 (MVP용 - SMS와 동일한 403 문제 해결)
            // if (!string.IsNullOrWhiteSpace(bearerToken))
            //     req.SetRequestHeader("Authorization", "Bearer " + bearerToken.Trim());
            req.timeout = Mathf.Max(1, requestTimeoutSec);

            Debug.Log($"[AccountVerForm] 1원 인증 시작 - POST {fullStartUrl}");
            Debug.Log($"[AccountVerForm] REQ body: {body}");
            Debug.Log($"[AccountVerForm] REQ body length(bytes): {bodyRaw.Length}");
            Debug.Log($"[AccountVerForm] REQ body hex preview: {ToHexPreview(bodyRaw, 128)}");
            Debug.Log($"[AccountVerForm] REQ headers: Content-Type=application/json, Accept=application/json");
            var t0 = Time.realtimeSinceStartup;

            yield return req.SendWebRequest();

            var elapsedMsStart = (Time.realtimeSinceStartup - t0) * 1000f;
            Debug.Log($"[AccountVerForm] 🔎 start 응답 수신: url={req.url}, code={(int)req.responseCode}, result={req.result}, error='{req.error}', elapsedMs={(int)elapsedMsStart}");

#if UNITY_2020_2_OR_NEWER
            bool hasError = req.result != UnityWebRequest.Result.Success;
#else
            bool hasError = req.isNetworkError || req.isHttpError;
#endif
            if (hasError)
            {
                string resp = req.downloadHandler != null ? req.downloadHandler.text : null;
                Debug.LogError($"[AccountVerForm] 🔥🔥🔥 1원 인증 시작 HTTP 에러!");
                Debug.LogError($"[AccountVerForm] 🔥🔥🔥 응답 코드: {(int)req.responseCode}");
                Debug.LogError($"[AccountVerForm] 🔥🔥🔥 에러 메시지: {req.error}");
                Debug.LogError($"[AccountVerForm] 🔥🔥🔥 서버 응답: {resp}");
                
                // 계좌번호 관련 오류 메시지 처리
                if ((int)req.responseCode == 400 || (int)req.responseCode == 404)
                {
                    Debug.LogError("[AccountVerForm] ❌ 존재하지 않는 계좌번호입니다.");
                    ShowAccountError("존재하지 않는 계좌번호입니다. 계좌번호를 다시 확인해주세요.");
                }
                else if ((int)req.responseCode >= 400 && !string.IsNullOrEmpty(resp))
                {
                    Debug.Log("[AccountVerForm] 🔥🔥🔥 에러지만 서버 응답이 있음. 파싱 시도:");
                    
                    try
                    {
                        var errorResponse = JsonUtility.FromJson<AccountStartResponse>(resp);
                        Debug.Log($"[AccountVerForm] 🔥🔥🔥 에러 응답 파싱 성공: transactionUniqueNo='{errorResponse.transactionUniqueNo}', accountNo='{errorResponse.accountNo}'");
                        if (!string.IsNullOrEmpty(errorResponse.transactionUniqueNo))
                        {
                            Debug.Log($"[AccountVerForm] 🔥🔥🔥 에러 응답에서 transactionUniqueNo 발견: {errorResponse.transactionUniqueNo}");
                            receivedAuthCode = errorResponse.transactionUniqueNo;
                        }
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogError($"[AccountVerForm] 🔥🔥🔥 에러 응답 파싱 실패: {e.Message}");
                        ShowAccountError("계좌 인증 중 오류가 발생했습니다. 계좌번호를 확인해주세요.");
                    }
                }
                else if ((int)req.responseCode == 500)
                {
                    ShowAccountError("존재하지 않는 계좌번호입니다. 계좌번호를 다시 확인해주세요.");
                }
                else
                {
                    ShowAccountError("네트워크 오류가 발생했습니다. 다시 시도해주세요.");
                }
                
                yield break;
            }

            var responseText = req.downloadHandler.text;
            Debug.Log($"[AccountVerForm] 1원 인증 시작 응답: {responseText}");

            // 응답에서 authCode 파싱
            try
            {
                Debug.Log($"[AccountVerForm] 🔥🔥🔥 원본 응답 전체: {responseText}");
        Debug.Log($"[AccountVerForm] 🔥🔥🔥 응답 길이: {responseText?.Length}");
        Debug.Log($"[AccountVerForm] 🔥🔥🔥 응답 타입: {responseText?.GetType()}");
                
                var startResponse = JsonUtility.FromJson<AccountStartResponse>(responseText);
                Debug.Log($"[AccountVerForm] 🔍 파싱된 transactionUniqueNo: '{startResponse.transactionUniqueNo}'");
                Debug.Log($"[AccountVerForm] 🔍 파싱된 accountNo: '{startResponse.accountNo}'");
                
                if (!string.IsNullOrEmpty(startResponse.transactionUniqueNo))
                {
                    receivedAuthCode = startResponse.transactionUniqueNo;  // transactionUniqueNo가 실제 인증코드
                    Debug.Log($"[AccountVerForm] ✅ authCode 수신 완료: {receivedAuthCode}");
                }
                else
                {
                    Debug.LogError("[AccountVerForm] ⚠️ transactionUniqueNo가 비어있습니다!");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[AccountVerForm] 🔥🔥🔥 JSON 파싱 오류: {e.Message}");
                Debug.LogError($"[AccountVerForm] 🔥🔥🔥 예외 타입: {e.GetType()}");
                Debug.LogError($"[AccountVerForm] 🔥🔥🔥 스택 트레이스: {e.StackTrace}");
                Debug.LogError($"[AccountVerForm] 🔥🔥🔥 전체 응답 내용: '{responseText}'");
                
                // 응답이 null이거나 비어있는지 확인
                if (string.IsNullOrEmpty(responseText))
                {
                    Debug.LogError("[AccountVerForm] 🔥🔥🔥 응답이 null 또는 비어있음!");
                }
                else
                {
                    Debug.Log($"[AccountVerForm] 🔥🔥🔥 응답 첫 문자: '{responseText[0]}'");
                    Debug.Log($"[AccountVerForm] 🔥🔥🔥 응답 마지막 문자: '{responseText[responseText.Length - 1]}'");
                    
                    // 혹시 다른 구조인지 확인하기 위해 키워드 검색
                    if (responseText.Contains("success"))
                        Debug.Log("[AccountVerForm] 🔥🔥🔥 응답에 'success' 키워드 발견!");
                    if (responseText.Contains("statusCode"))
                        Debug.Log("[AccountVerForm] 🔥🔥🔥 응답에 'statusCode' 키워드 발견!");
                    if (responseText.Contains("authCode"))
                        Debug.Log("[AccountVerForm] 🔥🔥🔥 응답에 'authCode' 키워드 발견!");
                    if (responseText.Contains("data"))
                        Debug.Log("[AccountVerForm] 🔥🔥🔥 응답에 'data' 키워드 발견!");
                }
            }
        }
    }

    /// <summary>
    /// 1원 인증 검증 (받은 authCode로 검증)
    /// </summary>
    public void VerifyAccount()
    {
        Debug.Log("[AccountVerForm] 🔥🔥🔥 VerifyAccount 호출됨!");
        var inputCode = pinHidden != null ? (pinHidden.value ?? "").Trim() : "";
        Debug.Log($"[AccountVerForm] 🔥🔥🔥 입력된 authCode(PinHidden): '{inputCode}' (len={inputCode.Length})");
        Debug.Log($"[AccountVerForm] 🔥🔥🔥 수신된 authCode(receivedAuthCode): '{receivedAuthCode}' (len={receivedAuthCode.Length})");
        var codeToUse = string.IsNullOrEmpty(inputCode) ? receivedAuthCode : inputCode;
        Debug.Log($"[AccountVerForm] 🔥🔥🔥 최종 사용 authCode: '{codeToUse}'");
        Debug.Log($"[AccountVerForm] 🔥🔥🔥 publicId: '{currentPublicId}'");
        Debug.Log($"[AccountVerForm] 🔥🔥🔥 accountNo: '{currentAccountNo}'");
        
        if (string.IsNullOrEmpty(codeToUse))
        {
            Debug.LogError("[AccountVerForm] 🔥🔥🔥 authCode가 없습니다. 먼저 1원 인증을 시작해주세요.");
            return;
        }
        
        Debug.Log("[AccountVerForm] 🔥🔥🔥 PostVerifyKyc 코루틴 시작");
        StartCoroutine(PostVerifyKyc(currentPublicId, currentAccountNo, codeToUse));
    }

    IEnumerator PostVerifyKyc(string publicId, string accountNo, string authCode)
    {
        Debug.Log("[AccountVerForm] 🔥🔥🔥 PostVerifyKyc 시작!");
        Debug.Log($"[AccountVerForm] 🔥🔥🔥 verifyApiUrl: '{verifyApiUrl}'");
        Debug.Log($"[AccountVerForm] 🔥🔥🔥 전달받은 publicId: '{publicId}'");
        Debug.Log($"[AccountVerForm] 🔥🔥🔥 전달받은 accountNo: '{accountNo}'");
        Debug.Log($"[AccountVerForm] 🔥🔥🔥 전달받은 authCode: '{authCode}'");
        
        if (string.IsNullOrWhiteSpace(verifyApiUrl))
        {
            Debug.LogError("[AccountVerForm] 🔥🔥🔥 verifyApiUrl이 비어있음!");
            yield break;
        }

        // baseUrl을 기준으로 최종 URL을 구성한다
        string baseUrl = GameManager.instance?.baseUrl ?? "http://J13C106.p.ssafy.io:8080/api/";
        string endpointVerify = verifyApiUrl;
        try
        {
            int idx = verifyApiUrl.IndexOf("/api/", System.StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                endpointVerify = verifyApiUrl.Substring(idx + 5);
            }
            else if (verifyApiUrl.StartsWith("http", System.StringComparison.OrdinalIgnoreCase))
            {
                var uri = new System.Uri(verifyApiUrl);
                endpointVerify = uri.AbsolutePath.TrimStart('/');
            }
            else
            {
                endpointVerify = verifyApiUrl.TrimStart('/');
            }
        }
        catch { endpointVerify = verifyApiUrl.TrimStart('/'); }

        string fullVerifyUrl = baseUrl.TrimEnd('/') + "/" + endpointVerify;

        // 요청 바디
        // {
        //   "publicId" : "01K5EH84AHVD08NADY6F5DP11T",
        //   "accountNo" : "9991157739764190",
        //   "authCode" : "7035"
        // }
        string body = "{\"publicId\":\"" + Escape(publicId) + "\",\"accountNo\":\"" + Escape(accountNo) + "\",\"authCode\":\"" + Escape(authCode) + "\"}";
        // 상세 로깅: 각 필드 값/길이/트림 비교
        var dbgPub2 = publicId ?? "";
        var dbgAcc2 = accountNo ?? "";
        var dbgAuth2 = authCode ?? "";
        Debug.Log($"[AccountVerForm] VERIFY fields: publicId='" + dbgPub2 + "' (len=" + dbgPub2.Length + ", trimmedLen=" + dbgPub2.Trim().Length + ")");
        Debug.Log($"[AccountVerForm] VERIFY fields: accountNo='" + dbgAcc2 + "' (len=" + dbgAcc2.Length + ", trimmedLen=" + dbgAcc2.Trim().Length + ")");
        Debug.Log($"[AccountVerForm] VERIFY fields: authCode='" + dbgAuth2 + "' (len=" + dbgAuth2.Length + ", trimmedLen=" + dbgAuth2.Trim().Length + ")");
        Debug.Log($"[AccountVerForm] 🔥🔥🔥 요청 바디: {body}");

        using (var req = new UnityWebRequest(fullVerifyUrl, "POST"))
        {
            var bodyRaw = Encoding.UTF8.GetBytes(body);
            req.uploadHandler   = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Accept", "application/json");
            // Authorization 헤더 제거 (MVP용 - SMS와 동일한 403 문제 해결)
            // if (!string.IsNullOrWhiteSpace(bearerToken))
            //     req.SetRequestHeader("Authorization", "Bearer " + bearerToken.Trim());
            req.timeout = Mathf.Max(1, requestTimeoutSec);

            Debug.Log($"[AccountVerForm] 🔥🔥🔥 계좌 인증 검증 요청 시작");
            Debug.Log($"[AccountVerForm] 🔥🔥🔥 POST URL: {fullVerifyUrl}");
            Debug.Log($"[AccountVerForm] 🔥🔥🔥 REQ body: {body}");
            Debug.Log($"[AccountVerForm] 🔥🔥🔥 REQ body length(bytes): {bodyRaw.Length}");
            Debug.Log($"[AccountVerForm] 🔥🔥🔥 REQ body hex preview: {ToHexPreview(bodyRaw, 128)}");
            Debug.Log($"[AccountVerForm] 🔥🔥🔥 REQ headers: Content-Type=application/json, Accept=application/json");
            var t1 = Time.realtimeSinceStartup;

            yield return req.SendWebRequest();
            
            Debug.Log($"[AccountVerForm] 🔥🔥🔥 verify 요청 완료 - 결과: {req.result}");
            // 반드시 바디를 먼저 찍어준다 (성공/실패 무관)
            var rawVerifyBody = req.downloadHandler != null ? req.downloadHandler.text : null;
            Debug.Log($"[AccountVerForm] >>> VERIFY RESPONSE BODY: {rawVerifyBody}");
            var elapsedMsVerify = (Time.realtimeSinceStartup - t1) * 1000f;
            Debug.Log($"[AccountVerForm] 🔎 verify 응답 수신: url={req.url}, code={(int)req.responseCode}, result={req.result}, error='{req.error}', elapsedMs={(int)elapsedMsVerify}");

#if UNITY_2020_2_OR_NEWER
            bool hasError = req.result != UnityWebRequest.Result.Success;
#else
            bool hasError = req.isNetworkError || req.isHttpError;
#endif
            if (hasError)
            {
                string resp = rawVerifyBody;
                Debug.LogError($"[AccountVerForm] 계좌 인증 검증 실패: {(int)req.responseCode} {req.error}\n[Body]{resp}");
                yield break;
            }

            var responseText = rawVerifyBody;
            Debug.Log($"[AccountVerForm] 계좌 인증 검증 응답: {responseText}");

            // 응답 파싱 (1) 기존 형태(statusCode/message) 시도
            bool parsed = false;
            try
            {
                var verifyResponse = JsonUtility.FromJson<AccountVerifyResponse>(responseText);
                if (verifyResponse != null && (verifyResponse.statusCode == 200 || verifyResponse.statusCode == 201))
                {
                    Debug.Log($"[AccountVerForm] ✅ Verify 성공(statusCode): {verifyResponse.statusCode}, message='{verifyResponse.message}'");
                    if (!navigatedToPin)
                    {
                        var router = GetComponent<AppRouter>();
                        if (router != null)
                        {
                            navigatedToPin = true;
                            // 카드 선택 기능 비활성화로 인해 IncomeSelect로 바로 이동
                            router.Navigate("IncomeSelect");
                        }
                    }
                    parsed = true;
                }
            }
            catch {}

            // 응답 파싱 (2) SUCCESS 포맷(status/transactionUniqueNo/accountNo)
            if (!parsed)
            {
                try
                {
                    var basic = JsonUtility.FromJson<VerifySuccessBasic>(responseText);
                    if (basic != null && string.Equals(basic.status, "SUCCESS", System.StringComparison.OrdinalIgnoreCase))
                    {
                        Debug.Log($"[AccountVerForm] ✅ Verify 성공(status): {basic.status}, transactionUniqueNo='{basic.transactionUniqueNo}', accountNo='{basic.accountNo}'");
                        if (!navigatedToPin)
                        {
                            var router = GetComponent<AppRouter>();
                            if (router != null)
                            {
                                navigatedToPin = true;
                                // 카드 선택 기능 비활성화로 인해 IncomeSelect로 바로 이동
                                router.Navigate("IncomeSelect");
                            }
                        }
                        parsed = true;
                    }
                }
                catch {}
            }

            if (!parsed)
            {
                Debug.LogWarning("[AccountVerForm] ⚠️ Verify 응답 형식을 인식하지 못했습니다. 원문을 확인하세요.");
            }
        }
    }

    static string Escape(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }

    /// <summary>
    /// 계좌번호 관련 오류 메시지 표시
    /// </summary>
    void ShowAccountError(string message)
    {
        Debug.LogError($"[AccountVerForm] 계좌 오류: {message}");
        
        // TODO: UI에 실제 오류 메시지 표시
        // 현재는 콘솔 로그로만 출력
        
        // 이전 화면(AccountForm)으로 돌아가기 (선택적)
        // var router = GetComponent<AppRouter>();
        // if (router != null) router.GoBack();
    }

    // 바이트 배열을 16진 미리보기 문자열로 변환 (디버그용)
    static string ToHexPreview(byte[] bytes, int max)
    {
        if (bytes == null) return "(null)";
        int n = Mathf.Min(bytes.Length, Mathf.Max(0, max));
        System.Text.StringBuilder sb = new System.Text.StringBuilder(n * 3);
        for (int i = 0; i < n; i++)
        {
            sb.Append(bytes[i].ToString("X2"));
            if (i < n - 1) sb.Append(' ');
        }
        if (bytes.Length > n) sb.Append(" ...");
        return sb.ToString();
    }
}

// 1원 인증 시작 응답 DTO (실제 서버 응답 구조에 맞춤)
[System.Serializable]
public class AccountStartResponse
{
    public string transactionUniqueNo;  // 실제 인증코드
    public string accountNo;
}

// 1원 인증 검증 응답 DTO
[System.Serializable]
public class AccountVerifyResponse
{
    public int statusCode;
    public string message;
}

[System.Serializable]
public class VerifySuccessBasic
{
    public string status;                // SUCCESS
    public string transactionUniqueNo;   // 성공 시 회신되는 고유 번호
    public string accountNo;
}