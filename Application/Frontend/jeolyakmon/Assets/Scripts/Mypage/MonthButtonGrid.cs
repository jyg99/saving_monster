using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class MonthButtonGrid : MonoBehaviour
{
    public GameObject buttonPrefab;               // 버튼 프리팹 (버튼 + TMP 텍스트 포함)
    public Transform contentParent;               // Scroll View Content 여기에 버튼들이 자식으로 들어감
    public WeeklyReportRequester weeklyReportRequester; // 호출할 객체

    private const int MonthCount = 12;

    void Start()
    {
        CreateMonthButtons();
    }

    void CreateMonthButtons()
    {
        // 기존 버튼 삭제
        foreach (Transform child in contentParent)
        {
            Destroy(child.gameObject);
        }

        for (int month = 1; month <= MonthCount; month++)
        {
            GameObject btnGO = Instantiate(buttonPrefab, contentParent);
            btnGO.name = $"MonthButton_{month}";

            TextMeshProUGUI tmp = btnGO.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null)
                tmp.SetText("{0}월", month);

            Button btn = btnGO.GetComponent<Button>();
            if(btn != null)
            {
                int capturedMonth = month; 
                btn.onClick.AddListener(() =>
                {
                    if(weeklyReportRequester != null)
                    {
                        weeklyReportRequester.RequestWeeklyReports(capturedMonth);
                    }
                    else
                    {
                        Debug.LogWarning("weeklyReportRequester가 할당되지 않았습니다.");
                    }
                });
            }
        }

        // Layout Group 및 Content Size Fitter가 있는 경우 자동 정렬됨
    }
}
