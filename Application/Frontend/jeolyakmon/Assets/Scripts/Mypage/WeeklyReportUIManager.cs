using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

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

    private List<WeeklyReportData> weeklyReports; // API에서 받아온 데이터 리스트

    // API에서 데이터 세팅 후 리스트 생성 호출
    public void SetWeeklyReports(List<WeeklyReportData> reports)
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
            WeeklyReportData data = weeklyReports[i];

            GameObject buttonGO = Instantiate(weekReportButtonPrefab, weekReportListParent);
            buttonGO.GetComponentInChildren<TextMeshProUGUI>().text = $"{data.weekOfMonth}주차 리포트";

            Button btn = buttonGO.GetComponent<Button>();
            btn.onClick.AddListener(() => OnWeekReportClicked(weekIndex));
        }
    }

    private void OnWeekReportClicked(int index)
    {
        if(index < 0 || index >= weeklyReports.Count) return;
        WeeklyReportData data = weeklyReports[index];
        ShowWeeklyDetail(data);
    }

    private void ShowWeeklyDetail(WeeklyReportData data)
    {
        detailViewPanel.SetActive(true);

        // 멘트
        mentText.text = data.ment;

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

            pieSlices.Add(new PieSliceData(category.amount, Random.ColorHSV())); 
        }

        // 파이차트 그리기 (PieChart는 직접 구현하거나 Asset store 활용)
        //pieChart.DrawPieChart(pieSlices);
    }
}

// 데이터 클래스 예시 (JSON 직렬화용)
[System.Serializable]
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

[System.Serializable]
public class CategoryData
{
    public int categoryId;
    public string categoryName;
    public float amount;
    public float prevAmount;
    public float diff;
    public float? rate;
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
