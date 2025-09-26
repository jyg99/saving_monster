using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MonthlyReportRequester : MonoBehaviour
{
    [Serializable]
    public class MonthlyReportData
    {
        public string monthStart;
        public string monthEnd;
        public int monthOfYear;
        public float monthlyBudget;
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
        public float? rate; // Nullable 타입으로 유지
    }

    [SerializeField]
    private string publicId;

    public MonthlyReportData[] monthlyReports;
    public MonthlyReportUIManager monthlyReportUIManager;

    private void Start()
    {
        // GameManager에서 userPublicId를 가져옵니다.
        publicId = GameManager.instance.userPublicId;
        // 앱 시작 시 바로 2025년 월간 리포트를 요청합니다.
        //RequestMonthlyReports(2025);
    }

    public void RequestMonthlyReports(int year)
    {
        // 엔드포인트를 월별 리포트에 맞게 수정합니다.
        string endpoint = $"reports/{publicId}/monthly/{year}";
        StartCoroutine(ApiHelper.GetRequest(endpoint, OnMonthlyReportResponse));
    }

    private void OnMonthlyReportResponse(string json, bool success)
    {
        if (!success)
        {
            Debug.LogError("월간 리포트 정보 수신 실패: " + json);
            return;
        }

        try
        {
            // 응답 JSON은 배열 형태이므로 JsonHelper를 사용하여 파싱합니다.
            monthlyReports = JsonHelper.FromJson<MonthlyReportData>(json);
            Debug.Log($"월간 리포트 {monthlyReports.Length}개 수신 완료.");

            // UIManager에 데이터를 전달하여 UI를 업데이트합니다.
            if (monthlyReportUIManager != null)
            {
                monthlyReportUIManager.SetMonthlyReports(new List<MonthlyReportData>(monthlyReports));
            }
        }
        catch (Exception e)
        {
            Debug.LogError("JSON 파싱 실패: " + e.Message);
        }
    }
}
