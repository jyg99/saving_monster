using System;
using System.IO;
using UnityEngine;

public static class WavEncoder
{
    public static byte[] FromAudioClip(AudioClip clip)
    {
        if (clip == null) throw new ArgumentNullException(nameof(clip));
        var samples = new float[clip.samples * clip.channels];
        clip.GetData(samples, 0);

        byte[] pcm16 = FloatToPCM16(samples);

        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms);

        int sampleRate = clip.frequency;
        short channels = (short)clip.channels;
        short bitsPerSample = 16;
        int byteRate = sampleRate * channels * (bitsPerSample / 8);
        short blockAlign = (short)(channels * (bitsPerSample / 8));
        int dataChunkSize = pcm16.Length;
        int riffChunkSize = 36 + dataChunkSize;

        bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
        bw.Write(riffChunkSize);
        bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));

        bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
        bw.Write(16);
        bw.Write((short)1);
        bw.Write(channels);
        bw.Write(sampleRate);
        bw.Write(byteRate); 
        bw.Write(blockAlign);
        bw.Write(bitsPerSample);

        bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
        bw.Write(dataChunkSize);
        bw.Write(pcm16);

        return ms.ToArray();
    }

    private static byte[] FloatToPCM16(float[] samples)
    {
        var bytes = new byte[samples.Length * 2];
        int i = 0;
        foreach (var f in samples)
        {
            float clamped = Mathf.Clamp(f, -1f, 1f);
            short v = (short)Mathf.RoundToInt(clamped * short.MaxValue);
            bytes[i++] = (byte)(v & 0xFF);
            bytes[i++] = (byte)((v >> 8) & 0xFF);
        }
        return bytes;
    }
}