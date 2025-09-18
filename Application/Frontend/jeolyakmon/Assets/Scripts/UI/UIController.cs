using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class UIController : MonoBehaviour
{
    public static UIController instance { get; private set; }

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    [SerializeField]
    private GameObject mainPanel;
    [SerializeField]
    private GameObject reportPanel;
    [SerializeField]
    private GameObject shopPanel;
    [SerializeField]
    private GameObject myPagePanel;
    [SerializeField]
    private GameObject walletPanel;
    [SerializeField]
    private GameObject StatPanel;
    [SerializeField]
    private GameObject battleBtn;
    [SerializeField]
    private GameObject GoldShopPanel;
    [SerializeField]
    private GameObject CrystalShopPanel;
    public void OnReportBtnClicked()
    {
        reportPanel.SetActive(true);
        shopPanel.SetActive(false);
        myPagePanel.SetActive(false);
        walletPanel.SetActive(false);
        StatPanel.SetActive(false);
        battleBtn.SetActive(false);
    }

    public void OnShopBtnClicked()
    {
        shopPanel.SetActive(true);
        reportPanel.SetActive(false);
        myPagePanel.SetActive(false);
        walletPanel.SetActive(true);
        StatPanel.SetActive(false);
        battleBtn.SetActive(false);
        GoldShopPanel.SetActive(true);
        CrystalShopPanel.SetActive(false);
    }

    public void OnMyPageBtnClicked()
    {
        myPagePanel.SetActive(true);
        reportPanel.SetActive(false);
        shopPanel.SetActive(false);
        walletPanel.SetActive(false);
        StatPanel.SetActive(false);
        battleBtn.SetActive(false);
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
    }
    public void OnBattleBtnClicked()
    {
        SceneManager.LoadScene("3.Battle", LoadSceneMode.Single);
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
}
