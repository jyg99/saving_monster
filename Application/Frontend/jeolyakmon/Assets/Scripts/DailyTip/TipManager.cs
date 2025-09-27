using System.Collections.Generic;
using UnityEngine;
using System;
using TMPro;
using UnityEngine.InputSystem;
using DG.Tweening;

public class TipManager : MonoBehaviour
{
    public GameObject bubblePrefab;
    public Transform bubbleParent;
    
    
    private List<string> tips = new List<string>();
    private int currentTipIndex = 0;
    private GameObject currentBubble;

    void Start()
    {
        string date = DateTime.Now.ToString("yyyy-MM-dd");
        string endpoint = $"reports/{GameManager.instance.userPublicId}/daily/{date}/tips";
        StartCoroutine(ApiHelper.GetRequest(endpoint, OnTipsReceived));
    }

    void OnTipsReceived(string response, bool success)
    {
        if (success)
        {
            TipsResponse tipsRes = JsonUtility.FromJson<TipsResponse>(response);
            tips = new List<string>(tipsRes.tips);

            // 첫 tip 표시
            ShowTip(0);
        }
        else
        {
            Debug.LogError("Failed to load tips: " + response);
        }
    }

    void ShowTip(int index)
    {
        if (currentBubble != null)
            Destroy(currentBubble);

        if (tips.Count == 0) return;

        currentBubble = Instantiate(bubblePrefab, bubbleParent);
        var textComp = currentBubble.GetComponentInChildren<TextMeshProUGUI>();
        // 텍스트 초기화
        textComp.DOKill();
        textComp.text = "";
        // DOTween 타이핑 애니메이션 시작
        textComp.DOText(tips[index], 2f);  // 2초 동안 점차 출력
    }

    // 터치(혹은 클릭) 이벤트 바인딩
    void Update()
    {
        // 마우스 왼쪽 클릭
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            NextTip();
        }

        // 터치 입력 체크 (첫 번째 터치가 시작됐을 때)
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed && Touchscreen.current.primaryTouch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Began)
        {
            NextTip();
        }
    }

    void NextTip()
    {
        if (tips.Count == 0) return;
        currentTipIndex = (currentTipIndex + 1) % tips.Count;
        ShowTip(currentTipIndex);
    }

    [Serializable]
    public class TipsResponse
    {
        public string[] tips;
    }
}