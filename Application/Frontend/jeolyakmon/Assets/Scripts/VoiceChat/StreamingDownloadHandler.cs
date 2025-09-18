using System;
using UnityEngine;
using UnityEngine.Networking;

public class StreamingDownloadHandler : DownloadHandlerScript
{
    private readonly StreamingAudioPlayer _player;
    private byte[] _headerBuf = new byte[0];
    private bool _headerParsed = false;

private int _channels;
private int _sampleRate;
private short _bitsPerSample;

public StreamingDownloadHandler(StreamingAudioPlayer player) : base()
{
    _player = player;
}

protected override bool ReceiveData(byte[] data, int dataLength)
{
    if (data == null || dataLength == 0) return true;

    if (!_headerParsed)
    {
        int oldLen = _headerBuf.Length;
        Array.Resize(ref _headerBuf, oldLen + dataLength);
        Buffer.BlockCopy(data, 0, _headerBuf, oldLen, dataLength);

        if (_headerBuf.Length >= 44)
        {
            TryParseWavHeader(_headerBuf, out int dataStart);
            if (_headerParsed)
            {
                _player.Init(_channels, _sampleRate, bufferSeconds: 10);

                if (dataStart >= 0 && _headerBuf.Length > dataStart)
                {
                    var firstPcm = new byte[_headerBuf.Length - dataStart];
                    Buffer.BlockCopy(_headerBuf, dataStart, firstPcm, 0, firstPcm.Length);
                    _player.PushPcm16(firstPcm);
                }
                _headerBuf = Array.Empty<byte>();
            }
        }
    }
    else
    {
        var copy = new byte[dataLength];
        Buffer.BlockCopy(data, 0, copy, 0, dataLength);
        _player.PushPcm16(copy);
    }

    return true;
}

private void TryParseWavHeader(byte[] bytes, out int dataStart)
{
    dataStart = -1;
    try
    {
        if (bytes.Length < 44) return;
        if (System.Text.Encoding.ASCII.GetString(bytes, 0, 4) != "RIFF") return;
        if (System.Text.Encoding.ASCII.GetString(bytes, 8, 4) != "WAVE") return;

        int offset = 12;
        while (offset + 8 <= bytes.Length)
        {
            string chunkId = System.Text.Encoding.ASCII.GetString(bytes, offset, 4);
            int chunkSize = BitConverter.ToInt32(bytes, offset + 4);
            offset += 8;

            if (chunkId == "fmt ")
            {
                short audioFormat = BitConverter.ToInt16(bytes, offset + 0);
                _channels = BitConverter.ToInt16(bytes, offset + 2);
                _sampleRate = BitConverter.ToInt32(bytes, offset + 4);
                int byteRate = BitConverter.ToInt32(bytes, offset + 8);
                short blockAlign = BitConverter.ToInt16(bytes, offset + 12);
                _bitsPerSample = BitConverter.ToInt16(bytes, offset + 14);
                if (audioFormat != 1 || _bitsPerSample != 16)
                    throw new Exception($"Unsupported WAV: format={audioFormat}, bits={_bitsPerSample}");
                offset += chunkSize;
            }
            else if (chunkId == "data")
            {
                dataStart = offset;
                _headerParsed = true;
                return;
            }
            else
            {
                offset += chunkSize;
            }
        }
    }
    catch (Exception e)
    {
        Debug.LogWarning("WAV header parse error: " + e.Message);
    }
}

protected override void CompleteContent() { }
protected override float GetProgress() => 0f;
}