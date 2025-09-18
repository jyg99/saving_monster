using UnityEngine;
using UnityEngine.UI;

public class EncounterGaugeController : MonoBehaviour
{
    public float encounterGauge = 0f;
    public float maxGauge = 10f;

    // 스피드가 높을수록 gauge 증가 속도가 낮아지도록 계산
    public float baseIncreaseRate = 1f; // 기본 증가량 조절용 상수
    public Image encounterGaugeImage;
    // 플레이어 이동 방향 및 스피드(거리/초)를 받아서 호출
    public void UpdateEncounterGauge(float moveDistance, float speed)
    {
        if (speed <= 0) return;

        // 속도가 높을수록 증가폭이 줄도록 (예: 역수)
        float speedFactor = 1f / speed;

        // 이동 거리와 속도에 따른 증가량 계산
        float increaseAmount = moveDistance * baseIncreaseRate * speedFactor;

        encounterGauge += increaseAmount;
        if (encounterGauge > maxGauge)
            encounterGauge = maxGauge;

        Debug.Log($"Encounter Gauge: {encounterGauge}");
    }
}
