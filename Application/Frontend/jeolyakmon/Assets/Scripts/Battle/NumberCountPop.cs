using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class NumberCountPop : MonoBehaviour
{
    public TextMeshProUGUI numberText;   // UI Text 컴포넌트
    public float duration = 2f;   // 전체 카운트 업 시간
    public float popScale = 1.5f; // 커졌다가 원위치 크기
    public float popDuration = 0.3f; // 팝업 애니메이션 시간 (커짐+줄어듦)

    private Vector3 originalScale;

    void Awake()
    {
        originalScale = numberText.transform.localScale;
    }

    private void Start()
    {
       // CountUpTo(GameManager.instance.rewards);
    }

    public void CountUpTo(int targetNumber)
    {
        StopAllCoroutines();
        StartCoroutine(CountUpCoroutine(targetNumber));
    }

    IEnumerator CountUpCoroutine(int target)
    {
        float timer = 0f;
        int currentNumber = 0;
        
        while (timer < duration)
        {
            timer += Time.deltaTime;

            // 목표 숫자까지 점진 증가 (부동소수점 보정)
            float progress = Mathf.Clamp01(timer / duration);
            int newNumber = Mathf.FloorToInt(progress * target);

            if (newNumber > currentNumber)
            {
                currentNumber = newNumber;
                numberText.text = currentNumber.ToString();
                // 숫자가 바뀔 때마다 팝 애니메이션 실행
                StartCoroutine(PopAnimation());
            }

            yield return null;
        }

        // 완료 후 숫자 보정
        numberText.text = target.ToString();
        numberText.transform.localScale = originalScale;
    }

    IEnumerator PopAnimation()
    {
        float halfDuration = popDuration / 2f;
        float timer = 0f;

        // 커지기
        while (timer < halfDuration)
        {
            timer += Time.deltaTime;
            float scale = Mathf.Lerp(1f, popScale, timer / halfDuration);
            numberText.transform.localScale = originalScale * scale;
            yield return null;
        }

        timer = 0f;

        // 원래 크기로 돌아가기
        while (timer < halfDuration)
        {
            timer += Time.deltaTime;
            float scale = Mathf.Lerp(popScale, 1f, timer / halfDuration);
            numberText.transform.localScale = originalScale * scale;
            yield return null;
        }

        numberText.transform.localScale = originalScale;
    }
}
