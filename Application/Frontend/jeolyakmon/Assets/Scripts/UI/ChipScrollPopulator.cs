using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;
using System.Collections;

public class ChipScrollPopulator : MonoBehaviour
{
    [SerializeField] private RectTransform content;
    [SerializeField] private ChipItemView chipPrefab;
    [SerializeField] private ReportListPopulator reportList;

    private readonly List<ChipItemView> spawned = new List<ChipItemView>();
    private ChipItemView current;

    [SerializeField]
    private WeeklyReportRequester weeklyReportRequester;
    [SerializeField] private ChipData[] weeklyChips = new ChipData[]
    {
        new ChipData{ id=1, label="1월" }, new ChipData{ id=2, label="2월" },
        new ChipData{ id=3, label="3월" }, new ChipData{ id=4, label="4월" },
        new ChipData{ id=5, label="5월" }, new ChipData{ id=6, label="6월" },
        new ChipData{ id=7, label="7월" }, new ChipData{ id=8, label="8월" },
        new ChipData{ id=9, label="9월" }, new ChipData{ id=10, label="10월" },
        new ChipData{ id=11, label="11월" }, new ChipData{ id=12, label="12월" },
    };

    private void Awake()
    {
        Debug.Log($"[ChipScrollPopulator] Awake on '{name}'");
    }

    private void OnEnable()
    {
        Debug.Log($"[ChipScrollPopulator] OnEnable on '{name}'");
        ShowWeekly();
    }

    public void ShowWeekly()
    {
        Populate(weeklyChips);
    }

    private void Populate(ChipData[] items)
    {
        Debug.Log($"[ChipScrollPopulator] Populate start, itemCount={(items!=null ? items.Length : 0)}");

        for (int i = content.childCount - 1; i >= 0; i--)
            Destroy(content.GetChild(i).gameObject);
        spawned.Clear();
        current = null;

        RectTransform viewport = null;
        var scrollRect = content != null ? content.GetComponentInParent<ScrollRect>() : null;
        if (scrollRect != null) viewport = scrollRect.viewport;

        if (items != null)
        {
            foreach (var chip in items)
            {
                var view = Instantiate(chipPrefab, content);
                view.Bind(chip, OnChipSelected);

                view.DebugValidate("Populate", viewport);
                view.DebugVisibilityDeep("Populate");

                spawned.Add(view);

            }
        }

        // === 추가: 뷰포트가 준비될 때까지 1프레임 이상 지연 후 수동 배치 ===
        StartCoroutine(DeferredLayout(viewport));
        // =============================================================

        if (spawned.Count > 0)
        {
            SetCurrent(spawned[0]);
        }

        Debug.Log($"[ChipScrollPopulator] Populate complete, spawnedCount={spawned.Count}");
    }

    private IEnumerator DeferredLayout(RectTransform viewport)
    {
        // viewport 폭이 0이면 다음 프레임로 계속 미룸
        while (viewport && viewport.rect.width <= 0f)
            yield return null;

        LayoutSpawnedIntoViewport(viewport);
    }

    private void OnChipSelected(ChipData chip, ChipItemView sender)
    {
        Debug.Log($"[ChipScrollPopulator] OnChipSelected id={chip.id}, label={chip.label}");
        SetCurrent(sender);
        if (reportList != null) reportList.ShowForChip(chip.id.ToString());
    }

    private void SetCurrent(ChipItemView next)
    {
        if (current != null)
            current.SetSelected(false);
        current = next;
        if (current != null)
            current.SetSelected(true);
    }

    // ====== 여기부터: x 계산법만 교체 (첫 핀 worldX=600, 이후는 + (w+gap)) ======
    private void LayoutSpawnedIntoViewport(RectTransform viewport)
    {
        if (content == null || spawned.Count == 0) return;

        // 고정 크기/간격 (요청 사양)
        const float w    = 90f;
        const float h    = 90f;
        const float gapX = 65f;

        // 크기 보정(프리팹 내부 레이아웃 간섭 방지용)
        for (int i = 0; i < spawned.Count; i++)
        {
            var rt = spawned[i]?.GetComponent<RectTransform>();
            if (!rt) continue;
            rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, w);
            rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,   h);
        }

        // ── x만 강제: 첫 핀 worldX=600, 이후는 이전 핀 worldX + (w+gap)
        for (int i = 0; i < spawned.Count; i++)
        {
            var rt = spawned[i]?.GetComponent<RectTransform>();
            if (!rt) continue;

            if (i == 0)
            {
                Vector3 wp = rt.position; // 현재 월드 좌표
                wp.x = 180f;              // 첫 핀 최종 worldX 강제
                rt.position = wp;
            }
            else
            {
                var prev = spawned[i - 1].GetComponent<RectTransform>();
                Vector3 wp = prev.position;
                wp.x += (w + gapX);       // 직전 핀 기준 등차 이동
                rt.position = wp;
            }
        }

        // 세로 방향 크기만 안전하게 유지(기존 로직 존중)
        var size = content.sizeDelta;
        float minH = viewport ? viewport.rect.height : size.y;
        float safeH = Mathf.Max(minH, h); // 한 줄이므로 h 이상이면 충분
        content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, safeH);

        // 디버그
        Debug.Log($"[ChipScrollPopulator] Forced world pos X. First chip worldX={spawned[0].GetComponent<RectTransform>().position.x:0.##}");
    }
    // ====== 여기까지 x 계산 교체 ======
}
