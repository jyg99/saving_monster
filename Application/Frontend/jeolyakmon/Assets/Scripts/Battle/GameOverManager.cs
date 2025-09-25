using TMPro;
using UnityEngine;

public class GameOverManager : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI crystalText;
    void Start()
    {
        levelText.text="도달한 레벨 : "+PlayerDataManager.instance.level;
        crystalText.text="획득한 크리스탈 : "+PlayerDataManager.instance.gainedCrystal;
    }
    
}
