using System;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class StreamingAudioPlayer : MonoBehaviour
{
    public AudioSource audioSource;

    private float[] _ring;
    private int _writePos;
    private int _readPos;
    private int _available;
    private int _channels;
    private int _sampleRate;

    private AudioClip _clip;
    private readonly object _lock = new object();

    void Awake()
    {
        if (!audioSource) audioSource = GetComponent<AudioSource>();
    }

    public void Init(int channels, int sampleRate, int bufferSeconds = 10)
    {
        if (!audioSource) { Debug.LogError("AudioSource missing"); return; }

        _channels = channels;
        _sampleRate = sampleRate;

        int totalSamples = channels * sampleRate * bufferSeconds;
        _ring = new float[totalSamples];
        _writePos = _readPos = _available = 0;

        _clip = AudioClip.Create("TTS-Stream", sampleRate * bufferSeconds, channels, sampleRate, true, OnAudioRead, OnAudioSetPos);
        audioSource.clip = _clip;
        audioSource.loop = true;
        audioSource.Play();

        Debug.Log($"[PLAYER] Init ch={channels} sr={sampleRate} buf={bufferSeconds}s");
    }

    public void StopPlay()
    {
        if (audioSource != null) audioSource.Stop();
        _clip = null;
        _ring = null;
        _available = 0;
        _writePos = _readPos = 0;
    }

    private void OnAudioRead(float[] data)
    {
        if (_ring == null) { Array.Fill(data, 0f); return; }

        lock (_lock)
        {
            int need = data.Length;
            int toRead = Math.Min(need, _available);
            for (int i = 0; i < toRead; i++)
            {
                data[i] = _ring[_readPos];
                _readPos = (_readPos + 1) % _ring.Length;
            }
            _available -= toRead;
            for (int i = toRead; i < need; i++) data[i] = 0f;
        }
    }

    private void OnAudioSetPos(int newPos) { }

    public void PushPcm16(byte[] pcm16LE)
    {
        if (_ring == null || pcm16LE == null || pcm16LE.Length == 0) return;

        lock (_lock)
        {
            int samples = pcm16LE.Length / 2;
            for (int i = 0; i < samples; i++)
            {
                short v = (short)(pcm16LE[2 * i] | (pcm16LE[2 * i + 1] << 8));
                float f = Mathf.Clamp(v / 32768f, -1f, 1f);

                _ring[_writePos] = f;
                _writePos = (_writePos + 1) % _ring.Length;

                if (_available < _ring.Length) _available++;
                else _readPos = (_readPos + 1) % _ring.Length; // overrun: 오래된 샘플 버림
            }
        }
    }
}