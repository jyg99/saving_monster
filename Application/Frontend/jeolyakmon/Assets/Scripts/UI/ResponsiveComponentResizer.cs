using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class ResponsiveComponentResizer : MonoBehaviour
{
    [Range(0.01f, 0.20f)] public float defaultInputPercent  = 0.05f;
    [Range(0.01f, 0.20f)] public float defaultButtonPercent = 0.06f;
    [Range(0.01f, 0.20f)] public float defaultLabelPercent  = 0.04f;

    [Range(0.3f, 0.9f)] public float inputFontScale  = 0.55f;
    [Range(0.3f, 0.9f)] public float buttonFontScale = 0.55f;
    [Range(0.3f, 0.9f)] public float labelFontScale  = 0.5f;

    [Range(0.10f, 0.90f)] public float defaultInputWidthPercent  = 0.40f;
    [Range(0.10f, 0.90f)] public float defaultButtonWidthPercent = 0.25f;

    [Range(0.01f, 0.20f)] public float defaultResendPercent = 0.045f;
    [Range(0.01f, 0.20f)] public float defaultRemindPercent = 0.035f;

    [Range(0.3f, 0.9f)] public float resendFontScale = 0.55f;
    [Range(0.3f, 0.9f)] public float remindFontScale = 0.45f;

    UIDocument doc;
    VisualElement root;

    void OnEnable()
    {
        doc = GetComponent<UIDocument>();
        root = doc.rootVisualElement;
        if (root == null) return;

        root.RegisterCallback<GeometryChangedEvent>(_ => Apply());
        Apply();
    }

    void Apply()
    {
        if (root == null) return;
        var r = root.worldBound;
        float screenH = r.height;
        float screenW = r.width;
        if (screenH <= 0f || screenW <= 0f) return;

        foreach (var tf in root.Query<TextField>(className: "pill-input").ToList())
        {
            float ph = ExtractPercent(tf, "vh-", defaultInputPercent);
            float h  = Mathf.Round(screenH * ph);
            tf.style.height = h;

            float pw = ExtractPercent(tf, "vw-", defaultInputWidthPercent);
            float w  = Mathf.Round(screenW * pw);
            tf.style.width = w;

            var inner = tf.Q("unity-text-input");
            if (inner != null) inner.style.fontSize = h * inputFontScale;
        }

        foreach (var btn in root.Query<Button>(className: "btn").ToList())
        {
            float ph = ExtractPercent(btn, "vh-", defaultButtonPercent);
            float h  = Mathf.Round(screenH * ph);
            btn.style.height = h;

            float pw = ExtractPercent(btn, "vw-", defaultButtonWidthPercent);
            float w  = Mathf.Round(screenW * pw);
            btn.style.width = w;

            btn.style.fontSize = h * buttonFontScale;
        }

        foreach (var lbl in root.Query<Label>(className: "input-label").ToList())
        {
            float ph = ExtractPercent(lbl, "vh-", defaultLabelPercent);
            float h  = Mathf.Round(screenH * ph);
            lbl.style.fontSize = h * labelFontScale;
        }

        float sampleInputFontSize = 0f;
        var anyInput = root.Query<TextField>(className: "pill-input").First();
        if (anyInput != null)
        {
            var inner = anyInput.Q("unity-text-input");
            if (inner != null)
                sampleInputFontSize = inner.resolvedStyle.fontSize;
        }

        if (sampleInputFontSize > 0f)
        {
            foreach (var dash in root.Query<Label>(className: "rrn-dash").ToList())
                dash.style.fontSize = sampleInputFontSize;

            foreach (var mask in root.Query<Label>(className: "rrn-mask").ToList())
                mask.style.fontSize = sampleInputFontSize;
        }

        foreach (var rb in root.Query<Button>(className: "resend-btn").ToList())
        {
            float ph = ExtractPercent(rb, "vh-", defaultResendPercent);
            float h  = Mathf.Round(screenH * ph);
            rb.style.fontSize = h * resendFontScale;
        }

        foreach (var rt in root.Query<Label>(className: "remind-text").ToList())
        {
            float ph = ExtractPercent(rt, "vh-", defaultRemindPercent);
            float h  = Mathf.Round(screenH * ph);
            rt.style.fontSize = h * remindFontScale;
        }

        foreach (var slot in root.Query<Label>(className: "pin-input").ToList())
        {
            float ph = ExtractPercent(slot, "vh-", defaultInputPercent);
            float h  = Mathf.Round(screenH * ph);
            slot.style.height = h;

            float pw = ExtractPercent(slot, "vw-", defaultInputWidthPercent);
            float w  = Mathf.Round(screenW * pw);
            slot.style.width = w;

            float f = h * inputFontScale;
            slot.style.fontSize = f;

            if (sampleInputFontSize <= 0f)
            {
                sampleInputFontSize = f;

                foreach (var dash in root.Query<Label>(className: "rrn-dash").ToList())
                    dash.style.fontSize = sampleInputFontSize;

                foreach (var mask in root.Query<Label>(className: "rrn-mask").ToList())
                    mask.style.fontSize = sampleInputFontSize;
            }
        }
    }

    float ExtractPercent(VisualElement ve, string prefix, float fallback)
    {
        foreach (var cls in ve.GetClasses())
        {
            if (!cls.StartsWith(prefix)) continue;
            string num = cls.Substring(prefix.Length).Replace('_', '.');
            if (float.TryParse(num, NumberStyles.Float, CultureInfo.InvariantCulture, out float p) && p > 0f)
                return p * 0.01f;
        }
        return fallback;
    }
}
