using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Random = UnityEngine.Random;

public class WeeklyReportUIManager : MonoBehaviour
{
    [Header("List UI")]
    public GameObject weekReportButtonPrefab;
    public Transform weekReportListParent;

    [Header("Detail UI")]
    public GameObject detailViewPanel;
    public TextMeshProUGUI mentText;
    public Transform categoryListParent;
    public GameObject categoryItemPrefab; // 카테고리별 항목 UI 프리팹
    //public PieChart pieChart; // 파이차트 그리기용 컴포넌트 (예: 사용자 제작 또는 패키지)
    
    public Transform stackedBarParent; // Horizontal Layout Group 적용
    public GameObject barSegmentPrefab; // Image & 텍스트UI 포함된 프리팹
    public TextMeshProUGUI weekDateRangeText;
    public int barWidth;
    
    private List<WeeklyReportRequester.WeeklyReportData> weeklyReports; // API에서 받아온 데이터 리스트

    // API에서 데이터 세팅 후 리스트 생성 호출
    Dictionary<string, Color> categoryColors = new Dictionary<string, Color>
    {
        { "주유",       new Color(0.95f, 0.54f, 0.40f) },   // 주황색 계열
        { "대형마트",   new Color(0.20f, 0.45f, 0.82f) },   // 짙은 파랑
        { "교통",       new Color(0.25f, 0.75f, 0.60f) },   // 청록색
        { "교육, 육아", new Color(0.38f, 0.67f, 0.99f) },   // 하늘색
        { "통신",       new Color(0.13f, 0.54f, 0.90f) },   // 파란색
        { "해외직구",   new Color(0.99f, 0.57f, 0.38f) },   // 주황색
        { "식비",       new Color(0.16f, 0.71f, 0.50f) },   // 연두색
        { "카페, 간식", new Color(1.00f, 0.80f, 0.23f) },   // 노란색
        { "술, 유흥",   new Color(0.74f, 0.47f, 1.00f) },   // 보라색
        { "쇼핑",       new Color(1.00f, 0.49f, 0.56f) },   // 핑크색
        { "취미, 여가", new Color(0.20f, 0.66f, 0.86f) },   // 청록색
        { "미용",       new Color(1.00f, 0.51f, 0.21f) },   // 주황색
        { "여행, 숙박", new Color(0.39f, 0.38f, 0.95f) }    // 남색
    };
    public void SetWeeklyReports(List<WeeklyReportRequester.WeeklyReportData> reports)
    {
        weeklyReports = reports;
        PopulateWeekList();
    }

    private void PopulateWeekList()
    {
        // 기존 리스트 클리어
        foreach (Transform child in weekReportListParent)
            Destroy(child.gameObject);

        for (int i = 0; i < weeklyReports.Count; i++)
        {
            int weekIndex = i;
            WeeklyReportRequester.WeeklyReportData data = weeklyReports[i];

            GameObject buttonGO = Instantiate(weekReportButtonPrefab, weekReportListParent);
            buttonGO.GetComponentInChildren<TextMeshProUGUI>().text = $"{data.weekOfMonth}주차 리포트";

            Button btn = buttonGO.GetComponent<Button>();
            btn.onClick.AddListener(() => OnWeekReportClicked(weekIndex));
        }
    }

    private void OnWeekReportClicked(int index)
    {
        if(index < 0 || index >= weeklyReports.Count) return;
        WeeklyReportRequester.WeeklyReportData data = weeklyReports[index];
        ShowWeeklyDetail(data);
    }

    private void ShowWeeklyDetail(WeeklyReportRequester.WeeklyReportData data)
    {
        detailViewPanel.SetActive(true);

        // 멘트
        mentText.text = data.ment;
        weekDateRangeText.text = $"{data.weekStart} ~ {data.weekEnd}";
        // 카테고리 리스트 클리어
        foreach (Transform c in categoryListParent)
            Destroy(c.gameObject);

        // 카테고리별 지출 금액 리스트 생성
        List<PieSliceData> pieSlices = new List<PieSliceData>();
        foreach (var category in data.categories)
        {
            GameObject item = Instantiate(categoryItemPrefab, categoryListParent);
            var texts = item.GetComponentsInChildren<TextMeshProUGUI>();
            // texts[0]: 카테고리명, texts[1]: 지출금액 표시 (적절히 배치)
            texts[0].text = category.categoryName;
            texts[1].text = $"₩ {category.amount:n0}";
            float percentage = (data.total > 0) ? category.amount / data.total * 100f : 0f;
            texts[2].text = $"{percentage:F1}%";
            
            // label 오브젝트의 Image 색상 할당
            var labelObj = item.transform.Find("label");
            if (labelObj != null)
            {
                var img = labelObj.GetComponent<Image>();
                if (img != null)
                    img.color = categoryColors.TryGetValue(category.categoryName, out var color) ? color : Color.gray;
            }
        }

        // 라인차트 그리기 (PieChart는 직접 구현하거나 Asset store 활용)
        DrawStackedBar(data);
    }
    public void DrawStackedBar(WeeklyReportRequester.WeeklyReportData data)
    {
        // 기존 Bar 클리어
        foreach(Transform child in stackedBarParent)
            Destroy(child.gameObject);

        float total = data.total;
        foreach(var category in data.categories)
        {
            GameObject go = Instantiate(barSegmentPrefab, stackedBarParent);
            var rt = go.GetComponent<RectTransform>();
            var img = go.GetComponent<Image>();

            float percent = category.amount / total;
            rt.sizeDelta = new Vector2(barWidth * percent, rt.sizeDelta.y); // 800은 전체막대 width 예시
            img.color = categoryColors.TryGetValue(category.categoryName, out var color) ? color : Color.gray;

            //go.GetComponentInChildren<TextMeshProUGUI>().text = category.categoryName;
            go.GetComponentInChildren<TextMeshProUGUI>().text = "";
        }
    }
    
}



// 파이차트용 슬라이스 데이터 예시
public class PieSliceData
{
    public float value;
    public Color color;

    public PieSliceData(float val, Color col)
    {
        value = val;
        color = col;
    }
}
