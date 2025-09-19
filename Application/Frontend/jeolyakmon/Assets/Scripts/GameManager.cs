using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    public string baseUrl="https://j13c106.p.ssafy.io/api/";

    public int ablityIndex = 1;
    public string uuid = "01K5DD2H2FS5VK0S3SEHN5PFY4";
    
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
