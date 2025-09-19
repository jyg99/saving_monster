// Assets/Scripts/UI/GoalShow.cs
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;                 // Encoding.UTF8
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;      // UIDocument 사용 시 필요

[RequireComponent(typeof(UIDocument))]
public class GoalShow : MonoBehaviour
{
    [Header("API")]
    [SerializeField] private string apiUrl = "http://J13C106.p.ssafy.io:8080/api/kyc/one-won/start";
    [SerializeField] private string publicId = "10";
    [SerializeField] private int requestTimeoutSec = 10;

    void OnEnable()
    {
        long money = SumIncomeFromRouteData();
        StartCoroutine(PostBudget(publicId, money));
    }

    long SumIncomeFromRouteData()
    {
        if (RouteData.SelectedIncomes != null && RouteData.SelectedIncomes.Count > 0)
        {
            return RouteData.SelectedIncomes.Aggregate(0L, (acc, v) => acc + v);
        }

        Debug.LogWarning("[GoalShow] RouteData에 합산할 income 데이터가 없습니다. money=0으로 전송합니다.");
        return 0;
    }

    IEnumerator PostBudget(string publicId, long money)
    {
        if (string.IsNullOrWhiteSpace(apiUrl))
        {
            Debug.LogError("[GoalShow] apiUrl is empty");
            yield break;
        }

        string body = "{\"public_id\":\"" + Escape(publicId) + "\",\"money\":" + money + "}";

        using (var req = new UnityWebRequest(apiUrl, "POST"))
        {
            var bodyRaw = Encoding.UTF8.GetBytes(body);
            req.uploadHandler   = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Accept", "application/json");
            req.timeout = Mathf.Max(1, requestTimeoutSec);

            Debug.Log($"[GoalShow] POST {apiUrl}\nREQ body: {body}");

            yield return req.SendWebRequest();

#if UNITY_2020_2_OR_NEWER
            bool hasError = req.result != UnityWebRequest.Result.Success;
#else
            bool hasError = req.isNetworkError || req.isHttpError;
#endif
            if (hasError)
            {
                string resp = req.downloadHandler != null ? req.downloadHandler.text : null;
                Debug.LogError($"[GoalShow] API 실패: {(int)req.responseCode} {req.error}\n{resp}");
                yield break;
            }

            var text = req.downloadHandler.text;
            var preview = text != null && text.Length > 200 ? text.Substring(0, 200) + "..." : text;
            Debug.Log($"[GoalShow] RESP preview: {preview}");
        }
    }

    static string Escape(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}
