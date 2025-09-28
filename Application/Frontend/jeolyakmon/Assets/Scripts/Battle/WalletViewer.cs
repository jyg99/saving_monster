using System;
using TMPro;
using UnityEngine;

public class WalletViewer : MonoBehaviour
{

    [Serializable]
    public class WalletResponse
    {
        public int userId;
        public long gameCash;
        public long crystal;
    }

    public TextMeshProUGUI cashText;
    public TextMeshProUGUI crystalText;

    private void Start()
    {
        RefreshWallet();
    }

    private void OnEnable()
    {
        RefreshWallet();
    }
    /*
    private void Start()
    {
        string publicId = GameManager.instance.userPublicId;
        string endpoint = $"wallets/{publicId}";

        StartCoroutine(ApiHelper.GetRequest(endpoint, OnApiResponse));
    }
    */

    private void OnApiResponse(string response, bool success)
    {
        if (success)
        {
            WalletResponse wallet = JsonUtility.FromJson<WalletResponse>(response);

            cashText.text = wallet.gameCash.ToString();
            crystalText.text = wallet.crystal.ToString();
        }
        else
        {
            cashText.text = "Failed to load cash";
            crystalText.text = "Failed to load crystal";
        }
    }
    public void RefreshWallet()
    {
        string publicId = GameManager.instance.userPublicId;
        string endpoint = $"wallets/{publicId}";
        StartCoroutine(ApiHelper.GetRequest(endpoint, OnApiResponse));
    }
}
