using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class ResponsiveComponentResizer : MonoBehaviour
{
    [Header("Common defaults (vh/vw 기반)")]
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

    [Range(0.3f, 0.9f)] public float resendFontScale = 0.50f;
    [Range(0.3f, 0.9f)] public float remindFontScale = 0.45f;

    [Range(0.01f, 0.20f)] public float defaultH2Percent = 0.06f;
    [Range(0.3f, 0.9f)]  public float h2FontScale      = 0.60f;


    [Header("Card defaults")]
    // vh 0.15 → 화면 높이의 15%, vw 0.70 → 화면 너비의 70%
    [Range(0.05f, 0.60f)] public float defaultCardHeightPercent = 0.15f;
    [Range(0.10f, 0.95f)] public float defaultCardWidthPercent  = 0.70f;

    [Range(0.2f, 1.2f)] public float cardTitleFontScale = 0.35f;
    [Range(0.2f, 1.2f)] public float cardBodyFontScale  = 0.25f;
    [Range(0.2f, 1.2f)] public float cardMetaFontScale  = 0.20f;
    [Range(0.1f, 2.0f)] public float cardIconHeightScale = 0.70f;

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

    public void Apply()
    {
        if (root == null) return;
        var r = root.worldBound;
        float screenH = r.height;
        float screenW = r.width;
        if (screenH <= 0f || screenW <= 0f) return;

        // 1) TextField (pill-input)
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

        // 2) Button (.btn)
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

        // 3) Label (.input-label)
        foreach (var lbl in root.Query<Label>(className: "input-label").ToList())
        {
            float ph = ExtractPercent(lbl, "vh-", defaultLabelPercent);
            float h  = Mathf.Round(screenH * ph);
            lbl.style.fontSize = h * labelFontScale;
        }

        // 샘플 입력 폰트 크기 캐시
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

        // 4) Resend / Remind
        foreach (var rb in root.Query<Button>(className: "resend-btn").ToList())
        {
            float ph = ExtractPercent(rb, "vh-", defaultResendPercent);
            float h  = Mathf.Round(screenH * ph);
            rb.style.fontSize = h * resendFontScale;
        }

        foreach (var h2 in root.Query<Label>(className: "h2-text").ToList())
        {
            float ph = ExtractPercent(h2, "vh-", defaultH2Percent);
            float h  = Mathf.Round(screenH * ph);
            h2.style.fontSize = h * h2FontScale;
        }

        var remindAndSub = root.Query<Label>(className: "remind-text").ToList()
                       .Concat(root.Query<Label>(className: "sub-text").ToList());
        foreach (var rt in remindAndSub)
        {
            float ph = ExtractPercent(rt, "vh-", defaultRemindPercent);
            float h  = Mathf.Round(screenH * ph);
            rt.style.fontSize = h * remindFontScale;
        }

        // 5) PIN 슬롯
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

        foreach (var img in root.Query<VisualElement>(className: "one-won-send").ToList())
        {
            float ph = ExtractPercent(img, "vh-", 0.18f);
            float h  = Mathf.Round(screenH * ph);
            img.style.height = h;

            float pw = ExtractPercent(img, "vw-", 0.80f);
            float w  = Mathf.Round(screenW * pw);
            img.style.width  = w;

            img.style.alignSelf = Align.Center; // 가로 중앙 배치
        }

        // 6) CARD 사이즈 및 내부 요소
        foreach (var card in root.Query<VisualElement>(className: "card").ToList())
        {
            float ph = ExtractPercent(card, "vh-", defaultCardHeightPercent);
            float h  = Mathf.Round(screenH * ph);
            card.style.height = h;

            float pw = ExtractPercent(card, "vw-", defaultCardWidthPercent);
            float w  = Mathf.Round(screenW * pw);
            card.style.width = w;

            // 내부 텍스트
            foreach (var t in card.Query<Label>(className: "card-title").ToList())
                t.style.fontSize = h * cardTitleFontScale;

            foreach (var t in card.Query<Label>(className: "card-text").ToList())
                t.style.fontSize = h * cardBodyFontScale;

            foreach (var t in card.Query<Label>(className: "card-meta").ToList())
                t.style.fontSize = h * cardMetaFontScale;

            // 명시 클래스가 없더라도 카드 안의 Label 전반에 기본 본문 스케일 적용
            foreach (var t in card.Query<Label>().ToList())
            {
                if (!t.ClassListContains("card-title") &&
                    !t.ClassListContains("card-text")  &&
                    !t.ClassListContains("card-meta"))
                {
                    t.style.fontSize = h * cardBodyFontScale;
                }
            }

            // 아이콘/썸네일(배경이미지 기반)
            foreach (var ic in card.Query<VisualElement>(className: "card-icon").ToList())
            {
                float s = Mathf.Round(h * cardIconHeightScale);
                ic.style.height = s;
                ic.style.width  = s; // 정사각형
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
