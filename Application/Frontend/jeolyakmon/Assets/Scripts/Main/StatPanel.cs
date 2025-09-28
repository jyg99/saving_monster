using System;
using UnityEngine;

public class StatPanel : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    //public GameObject mailBoxPanel;
    public MailboxUIManager mailboxManager;
    private void OnEnable()
    {
        mailboxManager.StartCoroutine(mailboxManager.LoadMailbox());
    }
}
