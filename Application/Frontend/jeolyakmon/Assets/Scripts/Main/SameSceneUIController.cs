using UnityEngine;

public class SameSceneUIController : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private GameObject mailBoxPanel;
    [SerializeField] private GameObject detailReportPanel;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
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
