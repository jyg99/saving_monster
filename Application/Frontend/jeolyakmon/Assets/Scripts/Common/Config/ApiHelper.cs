using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public static class ApiHelper
{
    // GET 요청을 위한 헬퍼 함수
    public static IEnumerator GetRequest(string uri, Action<string, bool> callback)
    {
        using (UnityWebRequest webRequest = UnityWebRequest.Get(uri))
        {
            // 토큰이 있다면 헤더에 추가
            if (!string.IsNullOrEmpty(TokenManager.JwtToken))
            {
                webRequest.SetRequestHeader("Authorization", "Bearer " + TokenManager.JwtToken);
            }

            yield return webRequest.SendWebRequest();

            HandleResponse(webRequest, callback);
        }
    }

    // POST 요청을 위한 헬퍼 함수
    public static IEnumerator PostRequest(string uri, string jsonData, Action<string, bool> callback)
    {
        using (UnityWebRequest webRequest = new UnityWebRequest(uri, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            webRequest.uploadHandler = new UploadHandlerRaw(bodyRaw);
            webRequest.downloadHandler = new DownloadHandlerBuffer();
            webRequest.SetRequestHeader("Content-Type", "application/json");

            // 토큰이 있다면 헤더에 추가
            if (!string.IsNullOrEmpty(TokenManager.JwtToken))
            {
                webRequest.SetRequestHeader("Authorization", "Bearer " + TokenManager.JwtToken);
            }

            yield return webRequest.SendWebRequest();

            HandleResponse(webRequest, callback);
        }
    }

    // 공통 응답 처리 로직
    private static void HandleResponse(UnityWebRequest webRequest, Action<string, bool> callback)
    {
        switch (webRequest.result)
        {
            case UnityWebRequest.Result.ConnectionError:
            case UnityWebRequest.Result.DataProcessingError:
                Debug.LogError("Error: " + webRequest.error);
                callback?.Invoke(webRequest.error, false);
                break;
            case UnityWebRequest.Result.ProtocolError:
                Debug.LogError("HTTP Error: " + webRequest.error);
                callback?.Invoke(webRequest.error, false);
                break;
            case UnityWebRequest.Result.Success:
                Debug.Log("Received: " + webRequest.downloadHandler.text);
                callback?.Invoke(webRequest.downloadHandler.text, true);
                break;
        }
    }
}
