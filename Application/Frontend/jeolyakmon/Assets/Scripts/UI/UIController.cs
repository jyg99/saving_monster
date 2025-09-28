using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
public class UIController : MonoBehaviour
{
    public static UIController instance { get; private set; }

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        else
        {
            Destroy(gameObject);
        }
        
    }
    
    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
    
    [SerializeField]
    private GameObject mainPanel;
    [SerializeField]
    private GameObject reportPanel;
    [SerializeField]
    private GameObject shopPanel;
    [SerializeField]
    private GameObject myPagePanel;
    
    public GameObject walletPanel;
    [SerializeField]
    private GameObject StatPanel;
    [SerializeField]
    private GameObject battleBtn;
    [SerializeField]
    private GameObject GoldShopPanel;
    [SerializeField]
    private GameObject CrystalShopPanel;
    [SerializeField]
    private GameObject voiceChatPanel;

    public TextMeshProUGUI voiceChatText;

    GameObject mainBtnObj;
    GameObject shopBtnObj;
    GameObject reportBtnObj;
    GameObject mypageBtnObj;
    GameObject voiceChatBtnObj;
    GameObject voiceChatQuitBtnObj;
    private GameObject walletPanel_shop;
    private GameObject goldShopBtnObj;
    private GameObject crystalShopBtnObj;
    [SerializeField]
    private GameObject reportDetailPanel;
    [SerializeField] private GameObject mailBoxPanel;
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {

        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj == null)
        {
            Debug.LogError("Canvas ");
            return;
        }

        Transform canvasTransform = canvasObj.transform;


        
        mainPanel = canvasTransform.Find("MainPanel")?.gameObject;
        reportPanel = canvasTransform.Find("ReportPanel")?.gameObject;
        shopPanel = canvasTransform.Find("ShopPanel")?.gameObject;
        myPagePanel = canvasTransform.Find("MyPagePanel")?.gameObject;
        walletPanel = canvasTransform.Find("MainPanel/WalletPanel")?.gameObject;
        walletPanel_shop = canvasTransform.Find("ShopPanel/WalletPanel_shop")?.gameObject;
        StatPanel = canvasTransform.Find("MainPanel/StatPanel")?.gameObject; 
        battleBtn = canvasTransform.Find("MainPanel/BattleBtn")?.gameObject;
        
        reportDetailPanel= canvasTransform.Find("ReportPanel/ReportDetailPanel")?.gameObject;
        
        voiceChatBtnObj = canvasTransform.Find("MainPanel/VoiceChatBtn")?.gameObject;
        
        GoldShopPanel = canvasTransform.Find("ShopPanel/GoldShop")?.gameObject; //경로 모두 적어야됨.
        CrystalShopPanel = canvasTransform.Find("ShopPanel/CrystalShop")?.gameObject;
        voiceChatPanel = canvasTransform.Find("VoiceChatPanel")?.gameObject;

        mainBtnObj = canvasTransform.Find("ButtonBone/ButtonPanel/HomeBtn")?.gameObject;
        shopBtnObj = canvasTransform.Find("ButtonBone/ButtonPanel/ShopBtn")?.gameObject;
        reportBtnObj = canvasTransform.Find("ButtonBone/ButtonPanel/ReportBtn")?.gameObject;
        mypageBtnObj = canvasTransform.Find("ButtonBone/ButtonPanel/MypageBtn")?.gameObject;
        
        
        voiceChatQuitBtnObj = canvasTransform.Find("VoiceChatPanel/SessionEnd")?.gameObject;
        
        crystalShopBtnObj= canvasTransform.Find("ShopPanel/GoldShop/CrystalShopBtn")?.gameObject;
        goldShopBtnObj=canvasTransform.Find("ShopPanel/CrystalShop/GoldShopBtn")?.gameObject;
        
        Button crystalShopBtn=crystalShopBtnObj.GetComponent<Button>();
        Button goldShopBtn=goldShopBtnObj.GetComponent<Button>();
        crystalShopBtn.onClick.RemoveAllListeners();
        crystalShopBtn.onClick.AddListener(OnCrystalShopBtnClicked);
        goldShopBtn.onClick.RemoveAllListeners();
        goldShopBtn.onClick.AddListener(OnGoldShopBtnClicked);
        
        walletPanel.GetComponent<WalletViewer>().RefreshWallet();
        
        if (voiceChatPanel != null)
        {
            voiceChatText = voiceChatPanel.GetComponentInChildren<TextMeshProUGUI>();
        }
        else
        {
            Debug.LogWarning("VoiceChatPanel is null");
        }
        //
        Button voiceChatBtn = voiceChatBtnObj.GetComponent<Button>();
        voiceChatBtn.onClick.RemoveAllListeners();
        voiceChatBtn.onClick.AddListener(OnVoiceChatBtnClicked);
        Button voiceChatQuitBtn = voiceChatQuitBtnObj.GetComponent<Button>();
        voiceChatQuitBtn.onClick.RemoveAllListeners();
        voiceChatQuitBtn.onClick.AddListener(OnVoiceChatQuitBtnClicked);
        //
        Button battleButton = battleBtn.GetComponent<Button>();
        battleButton.onClick.RemoveAllListeners();
        battleButton.onClick.AddListener(OnBattleBtnClicked);

        Button mainBtn = mainBtnObj.GetComponent<Button>();
        mainBtn.onClick.RemoveAllListeners();
        mainBtn.onClick.AddListener(OnHomeBtnClicked);

        Button shopBtn = shopBtnObj.GetComponent<Button>();
        shopBtn.onClick.RemoveAllListeners();
        shopBtn.onClick.AddListener(OnShopBtnClicked);
        Button reportBtn = reportBtnObj.GetComponent<Button>();
        reportBtn.onClick.RemoveAllListeners();
        reportBtn.onClick.AddListener(OnReportBtnClicked);
        Button mypageBtn = mypageBtnObj.GetComponent<Button>();
        mypageBtn.onClick.RemoveAllListeners();
        mypageBtn.onClick.AddListener(OnMyPageBtnClicked);


    }

    public void OnReportBtnClicked()
    {
        reportPanel.SetActive(true);
        shopPanel.SetActive(false);
        myPagePanel.SetActive(false);
        walletPanel.SetActive(false);
        walletPanel_shop.SetActive(false);
        StatPanel.SetActive(false);
        battleBtn.SetActive(false);
        voiceChatBtnObj.SetActive(false);
        reportDetailPanel.SetActive(false);
        AudioManager.instance.PlayMainBGMIfNotPlaying();
    }

    public void OnVoiceChatBtnClicked()
    {
        voiceChatPanel.SetActive(true);
        EventSystem.current.SetSelectedGameObject(null);
        AudioManager.instance.StopBGM();
    }
    public void OnVoiceChatQuitBtnClicked()
    {
        voiceChatPanel.SetActive(false);
        voiceChatText.text = "";
        AudioManager.instance.PlayMainBGM();
    }
    public void OnShopBtnClicked()
    {
        shopPanel.SetActive(true);
        reportPanel.SetActive(false);
        myPagePanel.SetActive(false);
        walletPanel_shop.SetActive(true);
        walletPanel_shop.GetComponent<WalletViewer>().RefreshWallet();
        walletPanel.SetActive(false);
        StatPanel.SetActive(false);
        battleBtn.SetActive(false);
        voiceChatBtnObj.SetActive(false);

        GoldShopPanel.SetActive(true);
        CrystalShopPanel.SetActive(false);
        AudioManager.instance.PlayShopBGM();
    }

    public void OnMyPageBtnClicked()
    {
        myPagePanel.SetActive(true);
        reportPanel.SetActive(false);
        shopPanel.SetActive(false);
        walletPanel.SetActive(false);
        walletPanel_shop.SetActive(false);
        StatPanel.SetActive(false);
        battleBtn.SetActive(false);
        voiceChatBtnObj.SetActive(false);
        AudioManager.instance.PlayMainBGMIfNotPlaying();

    }

    public void OnHomeBtnClicked()
    {
        mainPanel.SetActive(true);
        reportPanel.SetActive(false);
        shopPanel.SetActive(false);
        myPagePanel.SetActive(false);
        walletPanel.SetActive(true);
        StatPanel.SetActive(true);
        battleBtn.SetActive(true);
        voiceChatBtnObj.SetActive(true);
        AudioManager.instance.PlayMainBGMIfNotPlaying();
    }
    public void OnBattleBtnClicked()
    {
        SceneManager.LoadScene("3.Battle", LoadSceneMode.Single);
    }
    public void LoadMainMenuScene()
    {
        SceneManager.LoadScene("2.Main", LoadSceneMode.Single);
    }
    public void OnGoldShopBtnClicked()
    {
        GoldShopPanel.SetActive(true);
        CrystalShopPanel.SetActive(false);
    }
    public void OnCrystalShopBtnClicked()
    {
        GoldShopPanel.SetActive(false);
        CrystalShopPanel.SetActive(true);
    }

    public void OnMailBoxReturnBtnClicked()
    {
        mailBoxPanel.SetActive(false);
    }
}
