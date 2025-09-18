using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class ScreenCenterRow : MonoBehaviour
{
    [Header("Targets")]
    public string rowClass = "screen-center-row";
    public string buttonClass = "btn";

    [Header("Behavior")]
    public bool matchRowHeightToButton = true;
    public bool runEveryLayout = false;
    UIDocument doc;
    VisualElement root;

    readonly Dictionary<VisualElement, float> appliedTx = new Dictionary<VisualElement, float>();
    IVisualElementScheduledItem tick;

    void OnEnable()
    {
        doc = GetComponent<UIDocument>();
        root = doc.rootVisualElement;
        if (root == null) return;

        // worldBound 계산된 다음 사이클에 1회 실행
        ScheduleRecenter();

        if (runEveryLayout)
            root.RegisterCallback<GeometryChangedEvent>(OnGeom);
    }

    void OnDisable()
    {
        if (runEveryLayout && root != null)
            root.UnregisterCallback<GeometryChangedEvent>(OnGeom);
        if (tick != null) { tick.Pause(); tick = null; }
    }

    void OnGeom(GeometryChangedEvent _)
    {
        Recenter();
    }

    void ScheduleRecenter()
    {
        if (tick != null) { tick.Pause(); tick = null; }
        tick = root.schedule.Execute(Recenter); // 한 프레임 뒤 1회
    }

    public void Recenter()
    {
        if (root == null) return;

        var row = root.Q<VisualElement>(className: rowClass);
        if (row == null) return;

        // (옵션) 행 높이를 버튼 높이에 맞춤
        if (matchRowHeightToButton)
        {
            var btn = row.Q<Button>(className: buttonClass);
            if (btn != null && btn.resolvedStyle.height > 0)
                row.style.height = btn.resolvedStyle.height;
        }

        var rootWB = root.worldBound;
        var rowWB  = row.worldBound;
        if (rootWB.width <= 0 || rowWB.width <= 0) return;

        // 현재까지 우리가 적용한 translateX
        float prevTx = 0f;
        appliedTx.TryGetValue(row, out prevTx);

        // 현재 중심 위치(translate 포함 상태)
        float rootCenterX = rootWB.x + rootWB.width * 0.5f;
        float rowCenterX  = rowWB.x  + rowWB.width  * 0.5f;

        // 이번 프레임에 추가로 필요한 이동량
        float delta = rootCenterX - rowCenterX;

        // 너무 미세하면 무시(픽셀/9-slice 오차 억제)
        if (Mathf.Abs(delta) < 0.5f) delta = 0f;

        float newTx = prevTx + delta;
        row.style.translate = new Translate(newTx, 0);
        appliedTx[row] = newTx;

        // 1회 모드면 스케줄 종료
        if (!runEveryLayout && tick != null) { tick.Pause(); tick = null; }
    }
}
