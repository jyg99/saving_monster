using UnityEngine;

public class EncounterManager : MonoBehaviour
{
    public float maxGauge = 10f;

    private int lastCheckedLevel = 0;
    private readonly float[] encounterProbabilities = new float[] { 20f, 30f, 50f, 50f, 50f, 50f, 70f, 80f, 90f, 100f };
    
    public GameObject encounterPrefab;
    public GameObject playerPrefab;
    public GameObject UIWindow;
    public BattleTestTrigger battleTrigger;
    public bool TryCheckEncounter(float encounterGauge)
    {
        int currentLevel = Mathf.FloorToInt(encounterGauge);

        if (currentLevel > lastCheckedLevel && currentLevel > 0 && currentLevel <= maxGauge)
        {
            lastCheckedLevel = currentLevel;
            float chance = encounterProbabilities[currentLevel - 1];
            float roll = Random.Range(0f, 100f);
            Debug.Log($"Encounter roll at level {currentLevel}: {roll} (need < {chance})");

            if (roll < chance)
            {
                EnterBattleScene();
                return true;
            }
        }
        return false;
    }

    private void EnterBattleScene()
    {
        Debug.Log("배틀 씬 진입!");
        // 씬 전환 (배틀 오브젝트 켜고, 기존 플레이어 비활성화)
        playerPrefab.SetActive(false);
        encounterPrefab.SetActive(true);
        UIWindow.SetActive(false);
        //인카운터 레벨 초기화
        lastCheckedLevel = 0;
        // SceneManager.LoadScene("BattleSceneName");
        //Camera.main.transform.position = new Vector3(0f, 0f, Camera.main.transform.position.z);
        battleTrigger.TriggerBattle();
    }
}
