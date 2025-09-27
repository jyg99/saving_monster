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
    bool isCompleted = false;
    bool keyboardShouldBeHidden = false;
    bool userDismissedKeyboard = false; // 사용자가 의도적으로 키보드를 닫았는지

    // 재사용 버퍼(할당 최소화)
    char[] _buf;

    // PIN 완료 이벤트
    public System.Action<string> OnPinCompleted;

    void OnEnable()
    {
        if (!doc) doc = GetComponent<UIDocument>();
        root = doc.rootVisualElement;
        _buf = new char[Mathf.Max(1, pinLength)];
        TryWire();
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
        if (hidden != null && isActiveAndEnabled && !isCompleted && !keyboardShouldBeHidden)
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
        
        // 컴포넌트 비활성화시 키보드 강제 숨김
        HideKeyboard();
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
        
        // 슬롯 개수와 pinLength 불일치 경고
        if (slots.Length != pinLength)
        {
            Log($"[PinInput] WARNING: Slot count ({slots.Length}) != pinLength ({pinLength}). Using pinLength as authority.");
        }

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

        // 포커스를 잃었을 때 사용자 의도 기록
        hidden.RegisterCallback<FocusOutEvent>(OnFocusOut);

        wired = true;
        Log($"[PinInput] wired OK: hidden=TRUE, slots={slots.Length}");
        Refresh();
    }

    void OnSlotClicked(ClickEvent evt)
    {
        if (hidden == null || isCompleted || keyboardShouldBeHidden) return;

        Log("[PinInput] pin-input clicked -> focus PinHidden");
        
        // 클릭은 사용자의 명시적 의도이므로 키보드를 다시 보여줌
        userDismissedKeyboard = false;
        hidden.Focus();
    }

    void OnFocusOut(FocusOutEvent e)
    {
        // 포커스를 잃었다 = 사용자가 키보드를 끄려는 의도
        // 이를 존중하고 자동 재포커스하지 않음
        Log("[PinInput] Focus lost - respecting user intent to dismiss keyboard");
        userDismissedKeyboard = true;
    }

    void OnKeyDown(KeyDownEvent e)
    {
        if (hidden == null || isCompleted) return;

        Log($"[PinInput] KeyDown: char='{e.character}' key={e.keyCode} current='{hidden?.value}'");

        // Enter/Done 키 처리
        if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
        {
            string currentValue = hidden.value ?? "";
            Log($"[PinInput] Enter key pressed. Current value: '{currentValue}' (length: {currentValue.Length}/{pinLength})");
            
            if (currentValue.Length == pinLength)
            {
                Log($"[PinInput] Enter key completing PIN: '{currentValue}'");
                CompletePinInput(currentValue);
                e.StopPropagation();
                return;
            }
            else
            {
                Log($"[PinInput] Enter key ignored - PIN not complete ({currentValue.Length}/{pinLength})");
            }
        }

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
        if (isCompleted) return;
        
        Log($"[PinInput] KeyUp: char='{e.character}' key={e.keyCode} current='{hidden?.value}'");

        // KeyUp에서는 포커스 재시도 하지 않음
        // 사용자가 키보드를 닫았다면 그 의도를 존중
    }

    void OnValueChanged(ChangeEvent<string> evt)
    {
        if (isCompleted) return;
        
        Refresh();
        
        // PIN이 완성되었는지 확인
        string currentValue = evt.newValue ?? "";
        Log($"[PinInput] Value changed: '{currentValue}' (length: {currentValue.Length}/{pinLength})");
        
        if (currentValue.Length == pinLength)
        {
            Log($"[PinInput] PIN length reached! Completing PIN: '{currentValue}'");
            // 약간의 지연을 주어 마지막 문자 입력이 완전히 처리되도록 함
            hidden.schedule.Execute(() =>
            {
                CompletePinInput(currentValue);
            }).StartingIn(100);
        }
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

        // 슬롯 표시(변경 시에만) - pinLength를 기준으로 함
        int maxSlots = Mathf.Min(slots.Length, pinLength);
        for (int i = 0; i < maxSlots; i++)
        {
            string want = (i < len) ? "*" : "";
            if (slots[i].text != want)
                slots[i].text = want;
        }
        
        // pinLength보다 많은 슬롯이 있는 경우 숨김
        for (int i = pinLength; i < slots.Length; i++)
        {
            if (slots[i].text != "")
                slots[i].text = "";
        }
    }

    void CompletePinInput(string pin)
    {
        if (isCompleted) return;
        
        isCompleted = true;
        keyboardShouldBeHidden = true;
        
        Log($"[PinInput] PIN completed: {pin}");
        
        // 키보드 숨기기
        HideKeyboard();
        
        // 완료 이벤트 호출
        OnPinCompleted?.Invoke(pin);
    }

    void HideKeyboard()
    {
        if (hidden == null) return;
        
        Log("[PinInput] Hiding keyboard...");
        
        // 포커스 제거
        hidden.Blur();
        
        // Unity의 키보드 숨김 처리
        if (TouchScreenKeyboard.visible)
        {
            TouchScreenKeyboard.hideInput = true;
        }
        
        // 모바일에서 키보드 강제 숨김
#if UNITY_ANDROID && !UNITY_EDITOR
        try 
        {
            using (AndroidJavaClass unityClass = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                AndroidJavaObject activity = unityClass.GetStatic<AndroidJavaObject>("currentActivity");
                AndroidJavaObject inputManager = activity.Call<AndroidJavaObject>("getSystemService", "input_method");
                AndroidJavaObject view = activity.Call<AndroidJavaObject>("getCurrentFocus");
                if (view != null)
                {
                    inputManager.Call<bool>("hideSoftInputFromWindow", view.Call<AndroidJavaObject>("getWindowToken"), 0);
                }
            }
        }
        catch (System.Exception ex)
        {
            Log($"[PinInput] Failed to hide Android keyboard: {ex.Message}");
        }
#endif

#if UNITY_IOS && !UNITY_EDITOR
        TouchScreenKeyboard.hideInput = true;
        if (TouchScreenKeyboard.visible)
        {
            // iOS에서 키보드 강제 종료
            hidden.focusable = false;
            hidden.schedule.Execute(() => {
                hidden.focusable = true;
            }).StartingIn(100);
        }
#endif
    }

    // 외부에서 PIN 재설정 (키보드 다시 표시)
    public void ResetPin()
    {
        if (hidden == null) return;
        
        Log("[PinInput] Resetting PIN...");
        
        isCompleted = false;
        keyboardShouldBeHidden = false;
        userDismissedKeyboard = false; // 리셋 시 사용자 의도도 리셋
        
        hidden.SetValueWithoutNotify("");
        Refresh();
        
        // 포커스 복원
        hidden.schedule.Execute(() =>
        {
            if (isActiveAndEnabled && !isCompleted)
            {
                hidden.Focus();
            }
        }).StartingIn(100);
    }

    // 현재 PIN 값 가져오기
    public string GetCurrentPin()
    {
        return hidden?.value ?? "";
    }

    // PIN 완료 상태 확인
    public bool IsCompleted()
    {
        return isCompleted;
    }
    
    // 사용자가 키보드를 다시 표시하고 싶을 때 호출 (예: "PIN 입력" 버튼 클릭)
    public void ShowKeyboard()
    {
        if (hidden == null || isCompleted) return;
        
        Log("[PinInput] Manually showing keyboard...");
        userDismissedKeyboard = false;
        hidden.Focus();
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
