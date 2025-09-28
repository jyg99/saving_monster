using System;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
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
        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = true;
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.loop = false;
    }



    [SerializeField] private AudioClip mainBGM;
    [SerializeField] private AudioClip shopBGM;
    [SerializeField] private AudioClip fieldBGM;
    [SerializeField] private AudioClip battleBGM;
    
    [SerializeField] private AudioClip playerHitSFX;
    [SerializeField] private AudioClip monsterHitSFX;
    [SerializeField]private AudioSource bgmSource;  // BGM 재생용, 루프
    [SerializeField]private AudioSource sfxSource;  // SFX 재생용, 단발

    public void PlayMainBGM()
    {
        PlayBGM(mainBGM);
    }

    public void PlayShopBGM()
    {
        PlayBGM(shopBGM);
    }

    public void PlayFieldBGM()
    {
        PlayBGM(fieldBGM);
    }

    public void PlayBattleBGM()
    {
        PlayBGM(battleBGM);
    }

    private void PlayBGM(AudioClip clip)
    {
        if (clip == null) return;

        if (bgmSource.clip == clip && bgmSource.isPlaying) return; // 이미 재생 중이면 무시

        bgmSource.clip = clip;
        bgmSource.Play();
    }

    public void PlayPlayerHitSFX()
    {
        PlaySFX(playerHitSFX);
    }

    public void PlayMonsterHitSFX()
    {
        PlaySFX(monsterHitSFX);
    }

    private void PlaySFX(AudioClip clip)
    {
        if (clip == null) return;

        sfxSource.PlayOneShot(clip);
        // PlayOneShot은 끝나면 자동으로 정지하므로 시간 조절 불필요
    }
    
    public void StopBGM()
    {
        if (bgmSource != null && bgmSource.isPlaying)
        {
            bgmSource.Stop();
        }
    }
    public void PlayMainBGMIfNotPlaying()
    {
        if (bgmSource.clip == mainBGM && bgmSource.isPlaying)
        {
            // 이미 mainBGM이 재생 중이면 아무 행동 안 함
            return;
        }
        else
        {
            // mainBGM이 아니거나 재생 중이 아니면 mainBGM 재생
            PlayBGM(mainBGM);
        }
    }
}
