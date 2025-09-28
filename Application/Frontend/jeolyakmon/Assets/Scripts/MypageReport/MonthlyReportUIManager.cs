using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Random = UnityEngine.Random;

public class MonthlyReportUIManager : MonoBehaviour
{
    [Header("List UI")]
    public GameObject monthReportButtonPrefab;
    public Transform monthReportListParent;

    [Header("Detail UI")]
    public GameObject detailViewPanel;
    public TextMeshProUGUI mentText;
    public Transform categoryListParent;
    public GameObject categoryItemPrefab;
    public TextMeshProUGUI monthDateRangeText;
    public Transform stackedBarParent; // Horizontal Layout Group 적용
    public GameObject barSegmentPrefab; // Image & 텍스트UI 포함된 프리팹

    public int barWidth;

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
    private List<MonthlyReportRequester.MonthlyReportData> monthlyReports;

    // Requester로부터 데이터를 받아 리스트 생성을 시작합니다.
    public void SetMonthlyReports(List<MonthlyReportRequester.MonthlyReportData> reports)
    {
        monthlyReports = reports;
        PopulateMonthList();
    }

    private void PopulateMonthList()
    {
        // 기존 리스트 아이템들을 모두 삭제합니다.
        foreach (Transform child in monthReportListParent)
            Destroy(child.gameObject);

        // 받아온 데이터만큼 버튼을 생성합니다.
        for (int i = 0; i < monthlyReports.Count; i++)
        {
            int monthIndex = i; // 클로저 문제를 피하기 위해 인덱스를 복사합니다.
            MonthlyReportRequester.MonthlyReportData data = monthlyReports[i];

            GameObject buttonGO = Instantiate(monthReportButtonPrefab, monthReportListParent);
            // 버튼 텍스트를 "O월 리포트"로 설정합니다.
            buttonGO.GetComponentInChildren<TextMeshProUGUI>().text = $"{data.monthOfYear}월 리포트";

            Button btn = buttonGO.GetComponent<Button>();
            btn.onClick.AddListener(() => OnMonthReportClicked(monthIndex));
        }
    }

    private void OnMonthReportClicked(int index)
    {
        if (index < 0 || index >= monthlyReports.Count) return;
        MonthlyReportRequester.MonthlyReportData data = monthlyReports[index];
        ShowMonthlyDetail(data);
    }

    private void ShowMonthlyDetail(MonthlyReportRequester.MonthlyReportData data)
    {
        detailViewPanel.SetActive(true);

        // 상세 뷰의 멘트를 설정합니다.
        mentText.text = data.ment;
        monthDateRangeText.text = $"{data.monthStart} ~ {data.monthEnd}";
        // 기존 카테고리 아이템들을 모두 삭제합니다.
        foreach (Transform c in categoryListParent)
            Destroy(c.gameObject);

        // 카테고리별 지출 내역을 UI에 표시합니다.
        foreach (var category in data.categories)
        {
            GameObject item = Instantiate(categoryItemPrefab, categoryListParent);
            var texts = item.GetComponentsInChildren<TextMeshProUGUI>();
            
            // 프리팹 구조에 따라 인덱스를 맞춰주세요.
            // 예: texts[0]는 카테고리명, texts[1]은 금액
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

        DrawStackedBar(data);
    }
    
    public void DrawStackedBar(MonthlyReportRequester.MonthlyReportData data)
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
            rt.sizeDelta = new Vector2(barWidth * percent, rt.sizeDelta.y);
            img.color = categoryColors.TryGetValue(category.categoryName, out var color) ? color : Color.gray;

            //go.GetComponentInChildren<TextMeshProUGUI>().text = category.categoryName;
            go.GetComponentInChildren<TextMeshProUGUI>().text = "";
        }
    }
}
