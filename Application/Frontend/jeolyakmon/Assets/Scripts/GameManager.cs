using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    public string baseUrl="https://j13c106.p.ssafy.io/api/";

    public int ablityIndex = 1;
    public string uuid = "01K5DD2H2FS5VK0S3SEHN5PFY4";
    public int currentPetId;
    private Button returnMainBtn;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);

            SceneManager.sceneLoaded += OnSceneLoadedGM;
        }
        else
        {
            Destroy(gameObject); // 중복 인스턴스가 있으면 파괴
        }
        
    }

    private void OnSceneLoadedGM(Scene scene, LoadSceneMode mode)
    {
        // 씬에 있는 버튼 다시 찾고 이벤트 등록
        Debug.Log("OnSceneLoaded GM occurred");
        GameObject btnObj = GameObject.FindWithTag("ReturnMainBtn");
        if (btnObj != null)
        {
            returnMainBtn = btnObj.GetComponent<Button>();
            if (returnMainBtn != null)
            {
                returnMainBtn.onClick.RemoveAllListeners();
                returnMainBtn.onClick.AddListener(ReturnHome);
            }
        }
        else
        {
            Debug.LogWarning("ReturnMainBtn 태그를 가진 버튼을 씬에서 찾을 수 없습니다.");
        }
    }
    public void ReturnHome()
    {
        SceneManager.LoadScene("2.Main");
    }
}
