using UnityEngine;
using UnityEngine.UIElements;

[DefaultExecutionOrder(200)]
[RequireComponent(typeof(UIDocument))]
public class PinInput : MonoBehaviour
{
    // ===== Config =====
    [SerializeField] UIDocument doc;
    [SerializeField] string hiddenFieldName = "PinHidden";
    [SerializeField] string slotClass = "pin-input";
    [SerializeField] int pinLength = 6;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    const bool LOG = true;
#else
    const bool LOG = false;
#endif

    // ===== State =====
    VisualElement root;
    TextField hidden;
    Label[] slots;
    bool wired;

    // 재사용 버퍼(할당 최소화)
    char[] _buf;

    void OnEnable()
    {
        // 현재 씬이 로그인 전용 씬인 경우에만 실행 (회원가입 씬에서는 다른 PinInput 사용)
        string currentSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (currentSceneName.Contains("Auth") || currentSceneName.Contains("1."))
        {
            // 로그인 씬에서만 PinInput 실행
            if (!doc) doc = GetComponent<UIDocument>();
            root = doc.rootVisualElement;
            _buf = new char[Mathf.Max(1, pinLength)];
            TryWire();
        }
        else
        {
            Log($"[PinInput] 현재 씬({currentSceneName})에서는 PinInput 비활성화");
            enabled = false;
        }
    }

    void Start()
    {
        // OnEnable 시점에 패널 준비 전인 경우 재시도
        if (!wired)
        {
            Log("[PinInput] Retrying wire in Start()");
            TryWire();
        }

        // 초기 포커스 지연 부여(일부 플랫폼/모드에서 안정화)
        if (hidden != null && wired)
            this.StartCoroutine(DelayedFocus(0.1f));
    }

    System.Collections.IEnumerator DelayedFocus(float sec)
    {
        yield return new WaitForSeconds(sec);
        if (hidden != null && isActiveAndEnabled)
        {
            Log("[PinInput] Setting initial focus...");
            hidden.Focus();
        }
    }

    void OnDisable()
    {
        if (slots != null)
        {
            for (int i = 0; i < slots.Length; i++)
                slots[i]?.UnregisterCallback<ClickEvent>(OnSlotClicked);
        }
        if (hidden != null)
        {
            hidden.UnregisterCallback<KeyDownEvent>(OnKeyDown);
            hidden.UnregisterCallback<KeyUpEvent>(OnKeyUp);
            hidden.UnregisterValueChangedCallback(OnValueChanged);
            hidden.UnregisterCallback<FocusOutEvent>(OnFocusOut);
        }
        wired = false;
    }

    void TryWire()
    {
        if (wired || root?.panel == null) return;

        hidden = root.Q<TextField>(hiddenFieldName);
        var slotList = root.Query<Label>(className: slotClass).ToList();
        slots = (slotList != null && slotList.Count > 0) ? slotList.ToArray() : null;

        if (hidden == null || slots == null || slots.Length == 0)
        {
            Log("[PinInput] wiring failed: hidden or slots not found");
            return;
        }

        // TextField 기본 세팅
        hidden.focusable = true;
        hidden.pickingMode = PickingMode.Position;
        hidden.maxLength = pinLength; // 길이 하드가드
        Log($"[PinInput] TextField setup - focusable: {hidden.focusable}, maxLength={hidden.maxLength}");

        // 슬롯 세팅 + 클릭 포커스
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].pickingMode = PickingMode.Position;
            slots[i].RegisterCallback<ClickEvent>(OnSlotClicked);
        }

        // 이벤트 등록 (최신 전파 규칙)
        hidden.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
        hidden.RegisterCallback<KeyUpEvent>(OnKeyUp, TrickleDown.TrickleDown);
        hidden.RegisterValueChangedCallback(OnValueChanged);

        // 포커스 잃었을 때만 복구 (폴링 제거)
        hidden.RegisterCallback<FocusOutEvent>(OnFocusOut);

        wired = true;
        Log($"[PinInput] wired OK: hidden=TRUE, slots={slots.Length}");
        Refresh();
    }

    void OnSlotClicked(ClickEvent evt)
    {
        if (hidden == null) return;

        Log("[PinInput] pin-input clicked -> focus PinHidden");

        // 이미 포커스면 재호출 불필요
        var fc = hidden.panel?.focusController;
        if (fc == null || fc.focusedElement != hidden)
        {
            hidden.Focus();
            // 일부 플랫폼에서 포커스 경쟁 시 한번 더 지연 시도
            hidden.schedule.Execute(() =>
            {
                var ok = hidden.panel?.focusController?.focusedElement == hidden;
                if (!ok) hidden.Focus();
                Log(ok ? "[PinInput] Focus OK" : "[PinInput] Focus retry");
            }).StartingIn(30);
        }
    }

    void OnFocusOut(FocusOutEvent e)
    {
        // 지나치게 공격적인 재포커스는 UX를 해칠 수 있어 약간 지연
        if (!isActiveAndEnabled || hidden == null) return;
        hidden.schedule.Execute(() =>
        {
            var fc = hidden.panel?.focusController;
            if (fc != null && fc.focusedElement != hidden)
            {
                Log("[PinInput] Focus lost -> regain");
                hidden.Focus();
            }
        }).StartingIn(10);
    }

    void OnKeyDown(KeyDownEvent e)
    {
        if (hidden == null) return;

        Log($"[PinInput] KeyDown: char='{e.character}' key={e.keyCode} current='{hidden?.value}'");

        // 허용 키: 숫자, 삭제/이동/확인 관련 키들
        bool isDigit = e.character != 0 && e.character >= '0' && e.character <= '9';
        bool isEditKey =
            e.keyCode == KeyCode.Backspace   ||
            e.keyCode == KeyCode.Delete      ||
            e.keyCode == KeyCode.LeftArrow   ||
            e.keyCode == KeyCode.RightArrow  ||
            e.keyCode == KeyCode.Tab         ||
            e.keyCode == KeyCode.Return      ||
            e.keyCode == KeyCode.KeypadEnter;

        if (!isDigit && !isEditKey)
        {
            Log($"[PinInput] blocked non-digit: char='{e.character}' key={e.keyCode}");
            // 기본 입력 차단 (신규 권장 방식)
            e.StopPropagation(); // 필요 시 StopImmediatePropagation
            hidden.panel?.focusController?.IgnoreEvent(e);
            return;
        }

        Log($"[PinInput] allowed input: char='{e.character}' key={e.keyCode}");
    }

    void OnKeyUp(KeyUpEvent e)
    {
        Log($"[PinInput] KeyUp: char='{e.character}' key={e.keyCode} current='{hidden?.value}'");

        // KeyUp에서도 포커스 유지 확인(필요 시만)
        var fc = hidden?.panel?.focusController;
        if (hidden != null && fc != null && fc.focusedElement != hidden)
        {
            Log("[PinInput] Focus lost on KeyUp, regaining...");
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

        // 숫자만 추출(최대 pinLength), GC 최소화를 위해 _buf 재사용
        string src = hidden.value ?? string.Empty;
        int len = 0;
        for (int i = 0; i < src.Length && len < pinLength; i++)
        {
            char c = src[i];
            if (c >= '0' && c <= '9')
                _buf[len++] = c;
        }

        // 값이 달라졌을 때만 TextField 갱신
        if (!StringEqualsDigits(src, _buf, len))
        {
            var newStr = new string(_buf, 0, len);
            hidden.SetValueWithoutNotify(newStr);
            src = newStr;
        }

        // 슬롯 표시(변경 시에만)
        for (int i = 0; i < slots.Length; i++)
        {
            string want = (i < len) ? "*" : "";
            if (slots[i].text != want)
                slots[i].text = want;
        }
    }

    bool StringEqualsDigits(string s, char[] buf, int len)
    {
        if (s.Length != len) return false;
        for (int i = 0; i < len; i++)
            if (s[i] != buf[i]) return false;
        return true;
    }

    static void Log(string msg)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (LOG) Debug.Log(msg);
#endif
    }
}
