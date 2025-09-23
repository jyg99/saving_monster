using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class ReportListPopulator : MonoBehaviour
{
    [SerializeField] private RectTransform content;

    public void ShowForChip(string chipId)
    {
        for (int i = content.childCount - 1; i >= 0; i--)
            Destroy(content.GetChild(i).gameObject);

        // API 호출 시작 위치
        StartCoroutine(FetchReportList(chipId));
    }

    private IEnumerator FetchReportList(string chipId)
    {
        // 예시: 여기서 실제 API를 호출하고 응답 파싱 후 PopulateList 호출
        yield return null;
        PopulateList(new List<string> { "샘플 보고서 A", "샘플 보고서 B" });
    }

    private void PopulateList(IEnumerable<string> rows)
    {
        foreach (var text in rows)
            CreateRow(text);
    }

    private void CreateRow(string text)
    {
        var go = new GameObject("Row", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(content, false);

        var uiText = go.GetComponent<Text>();
        uiText.text = text;
        uiText.alignment = TextAnchor.MiddleLeft;
        uiText.color = Color.white;
        uiText.font = Resources.GetBuiltinResource<Font>("NeoDunggeunmoPro-Regular.ttf");
        uiText.fontSize = 24;

        var le = go.GetComponent<LayoutElement>();
        le.preferredHeight = 48;
    }
}
