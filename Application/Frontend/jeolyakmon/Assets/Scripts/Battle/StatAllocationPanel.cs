using TMPro;
using System;
using UnityEngine;
using UnityEngine.UI;

public class StatAllocationPanel : MonoBehaviour
{
    public TMP_InputField amountInput;
        public Button halfBtn, maxBtn, applyBtn, cancelBtn;
        public TMP_Text availablePointsText;
        private int availablePoints;
        private Action<int> onApplyStat;
    
        public void Show(int available, Action<int> onApply)
        {
            availablePoints = available;
            onApplyStat = onApply;
            availablePointsText.text = $"남은 스탯 포인트: {availablePoints}";
            amountInput.text = "";
            gameObject.SetActive(true);
        }
    
        void Start()
        {
            halfBtn.onClick.AddListener(() =>
            {
                int half = availablePoints / 2;
                amountInput.text = half.ToString();
            });
            maxBtn.onClick.AddListener(() =>
            {
                amountInput.text = availablePoints.ToString();
            });
            applyBtn.onClick.AddListener(() =>
            {
                int val;
                if (int.TryParse(amountInput.text, out val) && val > 0 && val <= availablePoints)
                {
                    onApplyStat?.Invoke(val);
                    gameObject.SetActive(false);
                }
            });
            cancelBtn.onClick.AddListener(() => gameObject.SetActive(false));
        }
}
