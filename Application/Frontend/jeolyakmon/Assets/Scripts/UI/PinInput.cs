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

        foreach (var s in slots)
        {
            s.pickingMode = PickingMode.Position;
            s.RegisterCallback<ClickEvent>(OnSlotClicked);
        }

        // ⚠️ 이벤트 등록은 Focus 로직을 방해하지 않음
        hidden.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
        hidden.RegisterValueChangedCallback(OnValueChanged);

        wired = true;
        Debug.Log($"[PinInput] wired OK: hidden=TRUE, slots={slots.Length}");
        Refresh();
    }

    void OnSlotClicked(ClickEvent evt)
    {
        if (hidden == null) return;

        Debug.Log("[PinInput] pin-input clicked -> focus PinHidden");
        hidden.Focus();

        hidden.schedule.Execute(() =>
        {
            bool ok = hidden.panel != null &&
                      hidden.panel.focusController != null &&
                      hidden.panel.focusController.focusedElement == hidden;
            Debug.Log(ok ? "[PinInput] Focus OK" : "[PinInput] Focus FAIL");
        }).StartingIn(0);
    }

    void OnKeyDown(KeyDownEvent e)
    {
        if (e.character == 0) return;

        if (!char.IsDigit(e.character) &&
            e.keyCode != KeyCode.Backspace &&
            e.keyCode != KeyCode.Delete)
        {
            Debug.Log($"[PinInput] blocked non-digit: char='{e.character}' key={e.keyCode}");
            e.StopImmediatePropagation();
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
