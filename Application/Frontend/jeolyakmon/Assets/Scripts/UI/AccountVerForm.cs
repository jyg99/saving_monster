// Assets/Scripts/UI/AccountVerForm.cs
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class AccountVerForm : MonoBehaviour
{
    [Header("API")]
    [SerializeField] private string apiUrl = "http://J13C106.p.ssafy.io:8080/api/kyc/one-won/start";
    [SerializeField] private string publicId = "01K5EH84AHVD08NADY6F5DP11T";
    [SerializeField] private string accountNo = "9991157739764190";
    [SerializeField] private int requestTimeoutSec = 10;
    [SerializeField] private string bearerToken = ""; // 필요 시 토큰 세팅

    void OnEnable()
    {
        StartCoroutine(PostStartKyc(publicId, accountNo));
    }

    IEnumerator PostStartKyc(string publicId, string accountNo)
    {
        if (string.IsNullOrWhiteSpace(apiUrl))
        {
            Debug.LogError("[AccountVerForm] apiUrl is empty");
            yield break;
        }

        // 요청 바디
        // {
        //   "publicId" : "01K5EH84AHVD08NADY6F5DP11T",
        //   "accountNo" : "0012240755282606"
        // }
        string body = "{\"publicId\":\"" + Escape(publicId) + "\",\"accountNo\":\"" + Escape(accountNo) + "\"}";

        using (var req = new UnityWebRequest(apiUrl, "POST"))
        {
            var bodyRaw = Encoding.UTF8.GetBytes(body);
            req.uploadHandler   = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Accept", "application/json");
            if (!string.IsNullOrWhiteSpace(bearerToken))
                req.SetRequestHeader("Authorization", "Bearer " + bearerToken.Trim());
            req.timeout = Mathf.Max(1, requestTimeoutSec);

            Debug.Log($"[AccountVerForm] POST {apiUrl}\nREQ body: {body}");

            yield return req.SendWebRequest();

#if UNITY_2020_2_OR_NEWER
            bool hasError = req.result != UnityWebRequest.Result.Success;
#else
            bool hasError = req.isNetworkError || req.isHttpError;
#endif
            if (hasError)
            {
                string resp = req.downloadHandler != null ? req.downloadHandler.text : null;
                Debug.LogError($"[AccountVerForm] API 실패: {(int)req.responseCode} {req.error}\n{resp}");
                yield break;
            }

            var text = req.downloadHandler.text;
            var preview = text != null && text.Length > 200 ? text.Substring(0, 200) + "..." : text;
            Debug.Log($"[AccountVerForm] RESP preview: {preview}");
        }
    }

    static string Escape(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}
