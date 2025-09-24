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
        }
    }
}
