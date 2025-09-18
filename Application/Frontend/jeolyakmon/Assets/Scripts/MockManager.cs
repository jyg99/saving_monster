using System;
using UnityEngine;

public class MockManager : MonoBehaviour
{
    private static MockManager instance;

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
