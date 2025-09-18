using UnityEngine;
using System.Collections;

/// <summary>
/// EC2 서버 연결 상태 테스트용 스크립트
/// </summary>
public class ServerConnectionTest : MonoBehaviour
{
    [Header("서버 설정")]
    public string serverUrl = "http://J13C106.p.ssafy.io:8080/api/";
    public string testPhone = "01012345678";
    public string testCode = "123456";

    void Start()
    {
        Debug.Log("🔧 ServerConnectionTest 시작!");
        Debug.Log($"🌐 서버 URL: {serverUrl}");
    }

    [ContextMenu("1. 서버 연결 테스트")]
    public void TestServerConnection()
    {
        Debug.Log("=== 🌐 서버 연결 테스트 시작 ===");
        StartCoroutine(TestConnectionCoroutine());
    }

    [ContextMenu("2. SMS 요청 테스트")]
    public void TestSmsRequest()
    {
        Debug.Log("=== 📱 SMS 요청 테스트 시작 ===");
        StartCoroutine(TestSmsRequestCoroutine());
    }

    [ContextMenu("3. SMS 인증 테스트")]
    public void TestSmsVerify()
    {
        Debug.Log("=== 🔐 SMS 인증 테스트 시작 ===");
        StartCoroutine(TestSmsVerifyCoroutine());
    }

    [ContextMenu("4. 전체 플로우 테스트")]
    public void TestFullFlow()
    {
        Debug.Log("=== 🔄 전체 플로우 테스트 시작 ===");
        StartCoroutine(TestFullFlowCoroutine());
    }

    IEnumerator TestConnectionCoroutine()
    {
        using (var webRequest = UnityEngine.Networking.UnityWebRequest.Get(serverUrl))
        {
            Debug.Log($"📡 서버 연결 시도: {serverUrl}");
            
            yield return webRequest.SendWebRequest();

            switch (webRequest.result)
            {
                case UnityEngine.Networking.UnityWebRequest.Result.ConnectionError:
                case UnityEngine.Networking.UnityWebRequest.Result.DataProcessingError:
                    Debug.LogError($"❌ 서버 연결 실패: {webRequest.error}");
                    break;
                case UnityEngine.Networking.UnityWebRequest.Result.ProtocolError:
                    Debug.LogWarning($"⚠️ HTTP 오류: {webRequest.responseCode} - {webRequest.error}");
                    Debug.Log($"📄 응답: {webRequest.downloadHandler?.text ?? "없음"}");
                    break;
                case UnityEngine.Networking.UnityWebRequest.Result.Success:
                    Debug.Log($"✅ 서버 연결 성공! HTTP {webRequest.responseCode}");
                    Debug.Log($"📄 응답: {webRequest.downloadHandler.text}");
                    break;
            }
        }
    }

    IEnumerator TestSmsRequestCoroutine()
    {
        string endpoint = "auth/sms/request";
        string fullUrl = serverUrl + endpoint;
        string jsonData = $"{{\"phone\":\"{testPhone}\",\"purpose\":\"signup\"}}";

        Debug.Log($"📤 SMS 요청 URL: {fullUrl}");
        Debug.Log($"📤 요청 데이터: {jsonData}");

        using (var webRequest = new UnityEngine.Networking.UnityWebRequest(fullUrl, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            webRequest.uploadHandler = new UnityEngine.Networking.UploadHandlerRaw(bodyRaw);
            webRequest.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();
            webRequest.SetRequestHeader("Content-Type", "application/json");

            yield return webRequest.SendWebRequest();

            LogWebRequestResult(webRequest, "SMS 요청");
        }
    }

    IEnumerator TestSmsVerifyCoroutine()
    {
        string endpoint = "auth/sms/verify";
        string fullUrl = serverUrl + endpoint;
        string jsonData = $"{{\"phone\":\"{testPhone}\",\"code\":\"{testCode}\"}}";

        Debug.Log($"🔐 SMS 인증 URL: {fullUrl}");
        Debug.Log($"🔐 요청 데이터: {jsonData}");

        using (var webRequest = new UnityEngine.Networking.UnityWebRequest(fullUrl, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            webRequest.uploadHandler = new UnityEngine.Networking.UploadHandlerRaw(bodyRaw);
            webRequest.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();
            webRequest.SetRequestHeader("Content-Type", "application/json");

            yield return webRequest.SendWebRequest();

            LogWebRequestResult(webRequest, "SMS 인증");
        }
    }

    IEnumerator TestFullFlowCoroutine()
    {
        // 1단계: SMS 요청
        yield return TestSmsRequestCoroutine();
        yield return new WaitForSeconds(2f);

        // 2단계: SMS 인증
        yield return TestSmsVerifyCoroutine();

        Debug.Log("🎯 전체 플로우 테스트 완료!");
    }

    void LogWebRequestResult(UnityEngine.Networking.UnityWebRequest webRequest, string testName)
    {
        Debug.Log($"📊 [{testName}] 결과: {webRequest.result}");
        Debug.Log($"📊 [{testName}] HTTP 코드: {webRequest.responseCode}");

        switch (webRequest.result)
        {
            case UnityEngine.Networking.UnityWebRequest.Result.ConnectionError:
            case UnityEngine.Networking.UnityWebRequest.Result.DataProcessingError:
                Debug.LogError($"❌ [{testName}] 연결 실패: {webRequest.error}");
                break;
            case UnityEngine.Networking.UnityWebRequest.Result.ProtocolError:
                Debug.LogError($"❌ [{testName}] HTTP 오류: {webRequest.error}");
                Debug.LogError($"📄 [{testName}] 응답: {webRequest.downloadHandler?.text ?? "없음"}");
                break;
            case UnityEngine.Networking.UnityWebRequest.Result.Success:
                Debug.Log($"✅ [{testName}] 성공!");
                Debug.Log($"📄 [{testName}] 응답: {webRequest.downloadHandler.text}");
                break;
        }
    }

    [ContextMenu("GameManager 상태 확인")]
    public void CheckGameManagerStatus()
    {
        Debug.Log("=== 🎮 GameManager 상태 확인 ===");
        
        if (GameManager.instance == null)
        {
            Debug.LogError("❌ GameManager.instance가 null입니다!");
        }
        else
        {
            Debug.Log($"✅ GameManager.instance 존재");
            Debug.Log($"🌐 baseUrl: {GameManager.instance.baseUrl}");
        }

        if (SignupService.Instance == null)
        {
            Debug.LogWarning("⚠️ SignupService.Instance가 null입니다!");
        }
        else
        {
            Debug.Log($"✅ SignupService.Instance 존재");
            Debug.Log($"📱 currentPhone: {SignupService.Instance.currentPhone}");
            Debug.Log($"📊 currentStep: {SignupService.Instance.currentStep}");
        }
    }
}
