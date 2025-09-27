using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public static class ApiHelper
{
    // GET 요청
    public static IEnumerator GetRequest(string endpoint, Action<string, bool> callback)
    {
        string fullUrl = GameManager.instance.baseUrl + endpoint;

        using (UnityWebRequest webRequest = UnityWebRequest.Get(fullUrl))
        {
            AddAuthorizationHeader(webRequest);

            yield return webRequest.SendWebRequest();

            HandleResponse(webRequest, callback);
        }
    }

    // POST 요청
    public static IEnumerator PostRequest(string endpoint, string jsonData, Action<string, bool> callback)
    {
        string baseUrl = GameManager.instance?.baseUrl ?? "https://j13c106.p.ssafy.io/api/";
        string fullUrl = baseUrl + endpoint;
        
        Debug.Log($"[ApiHelper] API 요청: {fullUrl}");
        Debug.Log($"[ApiHelper] 요청 데이터: {jsonData}");
        Debug.Log($"[ApiHelper] BaseUrl: {baseUrl}");
        Debug.Log($"[ApiHelper] Endpoint: {endpoint}");

        using (UnityWebRequest webRequest = new UnityWebRequest(fullUrl, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            webRequest.uploadHandler = new UploadHandlerRaw(bodyRaw);
            webRequest.downloadHandler = new DownloadHandlerBuffer();
            webRequest.SetRequestHeader("Content-Type", "application/json");
            webRequest.SetRequestHeader("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");

            // AddAuthorizationHeader(webRequest); // 임시로 비활성화 - SMS 인증에는 Authorization 불필요
            
            Debug.Log($"[ApiHelper] 요청 헤더 설정 완료 - Content-Type: application/json");

            yield return webRequest.SendWebRequest();

            HandleResponse(webRequest, callback);
        }
    }

    public static void AddAuthorizationHeader(UnityWebRequest request)
    {
        if (!string.IsNullOrEmpty(GameManager.instance.JwtToken))
        {
            request.SetRequestHeader("Authorization", "Bearer " + GameManager.instance.JwtToken);
        }
    }

    private static void HandleResponse(UnityWebRequest webRequest, Action<string, bool> callback)
    {
        switch (webRequest.result)
        {
            case UnityWebRequest.Result.ConnectionError:
            case UnityWebRequest.Result.DataProcessingError:
                Debug.LogError($"API 연결 오류: {webRequest.error} | URL: {webRequest.url}");
                callback?.Invoke(webRequest.error, false);
                break;
            case UnityWebRequest.Result.ProtocolError:
                string errorDetails = $"HTTP {webRequest.responseCode}: {webRequest.error}";
                string responseBody = webRequest.downloadHandler?.text ?? "No response body";
                Debug.LogError($"API HTTP 오류: {errorDetails} | URL: {webRequest.url}");
                Debug.LogError($"응답 내용: {responseBody}");
                
                // 502 Bad Gateway 전용 추가 정보
                if (webRequest.responseCode == 502)
                {
                    Debug.LogError("502 Bad Gateway - 서버가 다운되었거나 로드밸런서 문제일 수 있습니다.");
                    Debug.LogError("서버 상태를 확인하거나 다른 엔드포인트를 시도해보세요.");
                }
                
                callback?.Invoke($"{errorDetails}\n{responseBody}", false);
                break;
            case UnityWebRequest.Result.Success:
                Debug.Log($"API 성공: {webRequest.responseCode} | URL: {webRequest.url}");
                callback?.Invoke(webRequest.downloadHandler.text, true);
                break;
        }
    }
}
