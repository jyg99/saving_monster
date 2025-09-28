using System;
using UnityEngine;

public class SameSceneUIController : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private GameObject mailBoxPanel;
    [SerializeField] private GameObject detailReportPanel;

    private void OnEnable()
    {
        AudioManager.instance.PlayMainBGMIfNotPlaying();
    }

    public void OnMailBoxReturnBtnClicked()
    {
        mailBoxPanel.SetActive(false);
    }
    public void OnMailBoxBtnClicked()
    {
        mailBoxPanel.SetActive(true);
    }

    public void OnDetailReportBackBtnClicked()
    {
        detailReportPanel.SetActive(false);
    }
}
