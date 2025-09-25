using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WeeklyReportRequester : MonoBehaviour
{
    [Serializable]
    public class WeeklyReportData
    {
        public float weeklyBudget;
        public string weekStart;
        public string weekEnd;
        public int weekOfMonth;
        public float total;
        public float previousTotal;
        public float difference;
        public float rate;
        public string ment;
        public List<CategoryData> categories;
    }

    [Serializable]
    public class CategoryData
    {
        public int categoryId;
        public string categoryName;
        public float amount;
        public float prevAmount;
        public float diff;
        public float? rate;
    }

    [SerializeField]
    private string publicId;

    public WeeklyReportData[] weeklyReports;
    public WeeklyReportUIManager weeklyReportUIManager;
    private void Start()
    {
        publicId = GameManager.instance.userPublicId;
        //RequestWeeklyReports();
    }

    public void RequestWeeklyReports(int month)
    {
        string endpoint = $"reports/{publicId}/weekly/{month}?year=2025";
        StartCoroutine(ApiHelper.GetRequest(endpoint, OnWeeklyReportResponse));
    }

    private void OnWeeklyReportResponse(string json, bool success)
    {
        if (!success)
        {
            Debug.LogError("주간 리포트 정보 수신 실패: " + json);
            return;
        }

        try
        {
            weeklyReports = JsonHelper.FromJson<WeeklyReportData>(json);
            Debug.Log($"주간 리포트 {weeklyReports.Length}개 수신 완료.");

            // TODO: 받은 데이터를 UI 등에 전달해서 표시하도록 처리
            weeklyReportUIManager.SetWeeklyReports(new List<WeeklyReportData>(weeklyReports));
        }
        catch (Exception e)
        {
            Debug.LogError("JSON 파싱 실패: " + e.Message);
        }
    }
}