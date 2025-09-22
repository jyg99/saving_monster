using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

[DefaultExecutionOrder(200)]
[RequireComponent(typeof(UIDocument))]
public class PinInput : MonoBehaviour
{
    [SerializeField] UIDocument doc;
    [SerializeField] string hiddenFieldName = "PinHidden";
    [SerializeField] string slotClass = "pin-input";

    VisualElement root;
    TextField hidden;
    Label[] slots;
    bool wired;

    void OnEnable()
    {
        if (!doc) doc = GetComponent<UIDocument>();
        root = doc.rootVisualElement;
        TryWire();
    }

    void Start()
    {
        // OnEnable에서 패널이 준비되지 않은 경우 재시도
        if (!wired)
        {
            Debug.Log("[PinInput] Retrying wire in Start()");
            TryWire();
        }
        
        // 초기 포커스 설정 (GAMEMODE 입력 문제 해결용)
        if (hidden != null && wired)
        {
            this.StartCoroutine(DelayedFocus());
        }
    }

    System.Collections.IEnumerator DelayedFocus()
    {
        yield return new UnityEngine.WaitForSeconds(0.1f);
        if (hidden != null)
        {
            Debug.Log("[PinInput] Setting initial focus...");
            hidden.Focus();
        }
    }

    void Update()
    {
        // 게임 모드에서 포커스가 자주 풀리는 문제 해결
        // 60fps 중 가끔씩만 체크 (성능 최적화)
        if (Time.frameCount % 30 == 0 && hidden != null && wired)
        {
            bool hasFocus = hidden.panel?.focusController?.focusedElement == hidden;
            if (!hasFocus && gameObject.activeInHierarchy)
            {
                Debug.Log("[PinInput] Auto-regaining focus...");
                hidden.Focus();
            }
        }
    }

    void OnDisable()
    {
        if (slots != null)
        {
            foreach (var s in slots)
                s.UnregisterCallback<ClickEvent>(OnSlotClicked);
        }
        if (hidden != null)
        {
            hidden.UnregisterCallback<KeyDownEvent>(OnKeyDown);
            hidden.UnregisterCallback<KeyUpEvent>(OnKeyUp);
            hidden.UnregisterValueChangedCallback(OnValueChanged);
        }
        wired = false;
    }

    void TryWire()
    {
        if (wired || root?.panel == null) return;

        hidden = root.Q<TextField>(hiddenFieldName);
        slots  = root.Query<Label>(className: slotClass).ToList().ToArray();

        if (hidden == null || slots == null || slots.Length == 0)
        {
            Debug.Log("[PinInput] wiring failed: hidden or slots not found");
            return;
        }

        // GAMEMODE 호환성을 위한 TextField 설정
        if (hidden != null)
        {
            hidden.focusable = true;
            hidden.pickingMode = PickingMode.Position;
            // CSS 스타일이 적용되도록 여기서는 최소한만 설정
            Debug.Log($"[PinInput] TextField setup - focusable: {hidden.focusable}");
        }

        foreach (var s in slots)
        {
            s.pickingMode = PickingMode.Position;
            s.RegisterCallback<ClickEvent>(OnSlotClicked);
        }

        // ⚠️ 이벤트 등록은 Focus 로직을 방해하지 않음
        hidden.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
        hidden.RegisterCallback<KeyUpEvent>(OnKeyUp, TrickleDown.TrickleDown);
        hidden.RegisterValueChangedCallback(OnValueChanged);

        wired = true;
        Debug.Log($"[PinInput] wired OK: hidden=TRUE, slots={slots.Length}");
        Refresh();
    }

    void OnSlotClicked(ClickEvent evt)
    {
        if (hidden == null) return;

        Debug.Log("[PinInput] pin-input clicked -> focus PinHidden");
        
        // GAMEMODE에서도 작동하도록 강제 포커스
        hidden.Focus();
        
        // Unity 2022+ 버전 호환성을 위한 추가 시도
        if (hidden.focusable)
        {
            hidden.schedule.Execute(() =>
            {
                hidden.Focus();
                
                bool ok = hidden.panel != null &&
                          hidden.panel.focusController != null &&
                          hidden.panel.focusController.focusedElement == hidden;
                Debug.Log(ok ? "[PinInput] Focus OK" : "[PinInput] Focus FAIL - retrying...");
                
                if (!ok)
                {
                    // 한 번 더 시도
                    hidden.Focus();
                }
            }).StartingIn(50); // 약간의 지연을 두고 실행
        }
    }

    void OnKeyDown(KeyDownEvent e)
    {
        Debug.Log($"[PinInput] KeyDown: char='{e.character}' key={e.keyCode} current='{hidden?.value}'");
        
        if (e.character == 0 && e.keyCode != KeyCode.Backspace && e.keyCode != KeyCode.Delete)
            return;

        if (!char.IsDigit(e.character) &&
            e.keyCode != KeyCode.Backspace &&
            e.keyCode != KeyCode.Delete)
        {
            Debug.Log($"[PinInput] blocked non-digit: char='{e.character}' key={e.keyCode}");
            e.StopImmediatePropagation();
            e.PreventDefault();
        }
        else
        {
            Debug.Log($"[PinInput] allowed input: char='{e.character}' key={e.keyCode}");
        }
    }

    void OnKeyUp(KeyUpEvent e)
    {
        Debug.Log($"[PinInput] KeyUp: char='{e.character}' key={e.keyCode} current='{hidden?.value}'");
        
        // KeyUp에서도 포커스가 유지되도록 확인
        if (hidden != null && !hidden.focusController?.focusedElement?.Equals(hidden) == true)
        {
            Debug.Log("[PinInput] Focus lost, regaining focus...");
            hidden.Focus();
        }
    }

    void OnValueChanged(ChangeEvent<string> evt)
    {
        Refresh();
    }

    void Refresh()
    {
        if (hidden == null || slots == null) return;

        var digits = new string(hidden.value.Where(char.IsDigit).Take(6).ToArray());
        if (hidden.value != digits)
            hidden.SetValueWithoutNotify(digits);

        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].text = (i < digits.Length) ? "*" : "";
        }
    }
}
