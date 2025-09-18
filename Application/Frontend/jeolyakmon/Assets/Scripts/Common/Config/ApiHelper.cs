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
        string baseUrl = GameManager.instance?.baseUrl ?? "http://J13C106.p.ssafy.io:8080/api/";
        string fullUrl = baseUrl + endpoint;
        
        Debug.Log($"API 요청: {fullUrl}");

        using (UnityWebRequest webRequest = new UnityWebRequest(fullUrl, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            webRequest.uploadHandler = new UploadHandlerRaw(bodyRaw);
            webRequest.downloadHandler = new DownloadHandlerBuffer();
            webRequest.SetRequestHeader("Content-Type", "application/json");
            webRequest.SetRequestHeader("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");

            // AddAuthorizationHeader(webRequest); // 임시로 비활성화 - SMS 인증에는 Authorization 불필요

            yield return webRequest.SendWebRequest();

            HandleResponse(webRequest, callback);
        }
    }

    private static void AddAuthorizationHeader(UnityWebRequest request)
    {
        if (!string.IsNullOrEmpty(TokenManager.JwtToken))
        {
            request.SetRequestHeader("Authorization", "Bearer " + TokenManager.JwtToken);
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
                Debug.LogError($"API HTTP 오류: {webRequest.responseCode} | {webRequest.error}");
                callback?.Invoke(webRequest.error, false);
                break;
            case UnityWebRequest.Result.Success:
                Debug.Log($"API 성공: {webRequest.responseCode}");
                callback?.Invoke(webRequest.downloadHandler.text, true);
                break;
        }
    }
}
