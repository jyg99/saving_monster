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
        string fullUrl = GameManager.instance.baseUrl + endpoint;

        using (UnityWebRequest webRequest = new UnityWebRequest(fullUrl, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
            webRequest.uploadHandler = new UploadHandlerRaw(bodyRaw);
            webRequest.downloadHandler = new DownloadHandlerBuffer();
            webRequest.SetRequestHeader("Content-Type", "application/json");

            AddAuthorizationHeader(webRequest);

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
