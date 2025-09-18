using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    public string baseUrl="http://J13C106.p.ssafy.io:8080/api/";

    public int ablityIndex = 1;
    public string uuid = "4";   
    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject); // 중복 인스턴스가 있으면 파괴
        }
    }
    
}
