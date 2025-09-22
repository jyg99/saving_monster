using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Text;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class VoiceChatRecorder : MonoBehaviour
{

    [Serializable] public class Stats { public int hp, atk, def, spd, crit; }
    [Serializable] public class Pet { public string name, species; public int stage; public Stats stats; }
    [Serializable] public class DailySpend { public string category; public int amount; }
    
    [Serializable]
    public class UserState
    {
        public string username;
        public string today;
        public int monthlyBudget;
        public int monthToDateSpend;
        public int yDailyBudget, yDailySpend, yCash;
        public int totalSavings, savingRate;
        public Pet pet;
        public DailySpend[] dailySpend;
        public string periodStart, asOfDate;
    }

    [Serializable] public class UserStateWrapper { public UserState userState; }

    [Header("References")]
    public AppConfig config;
    public StreamingAudioPlayer player;
    public Button btnSessionStart;
    public Button btnRecordToggle;
    public Button btnSessionEnd;
    public TMP_Text txtLog;
    
    
    
    public Sprite recordingIcon;
    public Sprite idleIcon;
    
    
    
    [Header("Recording Options")]
    [Tooltip("최대 녹음 길이(초)")]
    public int maxSeconds = 10;
    [Tooltip("RMS 레벨 로그를 켤지 여부")]
    public bool enableRmsLog = false;

    [Header("Chat UI")]
    public ScrollRect scroll;        // Scroll View의 ScrollRect
    public TMP_Text chatText;        // Content 아래의 TMP_Text
    public int maxLines = 300;       // 너무 길어지면 메모리 보호용 컷

    private readonly Queue<string> _lines = new Queue<string>();
    private readonly StringBuilder _sb = new StringBuilder();

    // ------- 아래 3개 유틸 함수를 추가 -------
    void AppendChat(string line)
    {
        ui?.Post(_ =>
        {
            // 큐에 쌓고 과하면 앞에서 제거
            _lines.Enqueue(line);
            while (_lines.Count > maxLines) _lines.Dequeue();

            // StringBuilder 재구성 (간단하고 안전)
            _sb.Clear();
            foreach (var l in _lines) _sb.AppendLine(l);
            if (chatText) chatText.text = _sb.ToString();

            // 스크롤 맨 아래로
            if (scroll)
            {
                Canvas.ForceUpdateCanvases();
                scroll.verticalNormalizedPosition = 0f;
            }
        }, null);
    }

    // 말풍선 모양(선택): 사용자/AI 색상 다르게 넣고 싶을 때
    string UserLine(string text) => $"<color=#5EC05E><b>YOU</b></color>  {Escape(text)}";
    string AiLine(string text) => $"<color=#6FA8FF><b>AI</b></color>   {Escape(text)}";

    string Escape(string s) => s?.Replace("<", "&lt;").Replace(">", "&gt;"); // TMP RichText 안전

    // ---- 내부 상태 ----
    private enum TurnState { Idle, Recording, Sending }
    private TurnState state = TurnState.Idle;

    private string sessionId;
    private bool isRecording;
    private AudioClip recording;
    private string micDevice;
    private int sampleRate = 24000;

    private ClientWebSocket ws;
    private CancellationTokenSource wsCts;
    private Task recvTask;

    // 이번 턴 동기화
    private volatile bool headerParsed = false;
    private byte[] carry = Array.Empty<byte>();
    private TaskCompletionSource<bool> ackTcs;
    private TaskCompletionSource<bool> doneTcs;

    // UI 컨텍스트
    private SynchronizationContext ui;
    private Coroutine levelCo;
    private float turnDeadline = 0f; // (선택) 타임아웃

    // JSON 파싱용(가벼운 파서)
    [Serializable]
    private class WsMsg { public string type; public string session_id; public int segments;
        public string text;     // STT/LLM 세그먼트 본문
        public int seq;         // (옵션) 세그먼트 번호
        public string turn_id;  // (옵션) 턴ID
        public double ts;       // (옵션) 타임스탬프

    }

    void Start()
    {
        ui = SynchronizationContext.Current;

        btnSessionStart.onClick.AddListener(async () =>
        {
            try { await StartSession(); }
            catch (Exception e) { Debug.LogError("StartSession error: " + e); }
        });
        btnSessionEnd.onClick.AddListener(() => { _ = EndSession(); });
        btnRecordToggle.onClick.AddListener(ToggleRecord);

        SetBtn("Record", true,idleIcon);
    }

    void Update()
    {
        // (선택) 응답 타임아웃
        if (state == TurnState.Sending && turnDeadline > 0f && Time.time > turnDeadline)
        {
            Log("⚠️ Timeout waiting for reply — resetting.");
            state = TurnState.Idle;
            SetBtn("Record", true,idleIcon);
            turnDeadline = 0f;
            ackTcs?.TrySetCanceled();
            doneTcs?.TrySetCanceled();
        }
    }

    private void OnDestroy() { _ = EndSession(); }
    private void OnApplicationQuit() { _ = EndSession(); }

    // ================= Session =================
    public async Task StartSession()
    {
        if (ws != null && ws.State == WebSocketState.Open)
        {
            Log("WS already connected");
            return;
        }

        // 1) 세션 생성
        string url = $"{config.baseUrl}/api/AI/sessions";
        using (var req = new UnityWebRequest(url, "POST"))
        {
            var state = new UserState
            {
                username = "gildong",
                today = "2025-09-15",
                monthlyBudget = 600000,
                monthToDateSpend = 700000,
                yDailyBudget = 20000,
                yDailySpend = 23000,
                yCash = 0,
                totalSavings = 350000,
                savingRate = 0,
                pet = new Pet
                {
                    name = "dog",
                    species = "dog",
                    stage = 2,
                    stats = new Stats { hp = 50, atk = 40, def = 20, spd = 30, crit = 10 }
                },
                dailySpend = new[] {
            new DailySpend { category="식비", amount=15000 },
            new DailySpend { category="카페 간식", amount=6000 },
            new DailySpend { category="교통", amount=2000 },
        },
                periodStart = "2025-09-01",
                asOfDate = "2025-09-15",
            };
            var wrapper = new UserStateWrapper { userState = state };

            string json = JsonUtility.ToJson(wrapper);
            Debug.Log($"[POST /sessions] {json}"); // 보내는 JSON 확인용
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
            req.uploadHandler = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");

            await req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success) { Log("Session creation failed: " + req.error); return; }
            sessionId = ExtractValue(req.downloadHandler.text, "session_id");
            Log("Session created: " + sessionId);
        }

        // 2) WS 연결
        var baseUri = new Uri(config.baseUrl);
        string scheme = baseUri.Scheme == "https" ? "wss" : "ws";
        string wsUrl =
            $"{scheme}://{baseUri.Host}{(baseUri.IsDefaultPort ? "" : (":" + baseUri.Port))}/api/AI/ws/voice?session_id={Uri.EscapeDataString(sessionId)}";

        wsCts = new CancellationTokenSource();
        ws = new ClientWebSocket();
        ws.Options.KeepAliveInterval = TimeSpan.FromSeconds(20);

        await ws.ConnectAsync(new Uri(wsUrl), wsCts.Token);
        Log("[WS] connected");

        // 3) 수신 루프 시작
        recvTask = ReceiveLoop();
    }

    public async Task EndSession()
    {
        // WS 종료 먼저
        if (ws != null)
        {
            try
            {
                if (ws.State == WebSocketState.Open)
                {
                    var bye = Encoding.UTF8.GetBytes("{\"type\":\"bye\"}");
                    await ws.SendAsync(new ArraySegment<byte>(bye), WebSocketMessageType.Text, true, CancellationToken.None);
                    await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None);
                }
            }
            catch { /* ignore */ }

            wsCts?.Cancel();
            try { if (recvTask != null) await recvTask; } catch { }
            ws.Dispose(); ws = null;
            
            ClearChat();
            
            Log("[WS] closed");
        }

        // 서버 세션 삭제
        if (!string.IsNullOrEmpty(sessionId))
        {
            string url = $"{config.baseUrl}/api/AI/sessions/{sessionId}";
            using (var req = UnityWebRequest.Delete(url))
            {
                await req.SendWebRequest();
            }
            sessionId = null;
            Log("Session ended");
        }

        player?.StopPlay();
        state = TurnState.Idle;
        SetBtn("Record", true,idleIcon);
    }

    // ================= Record / Send =================
    void ToggleRecord()
    {
        switch (state)
        {
            case TurnState.Idle:
                StartRecord();
                break;
            case TurnState.Recording:
                StopRecordAndSend();
                break;
            case TurnState.Sending:
                Log("⏳ Still sending/playing. Wait for the reply.");
                break;
        }
    }

    bool PickMicAndRate(out string device, out int rate)
    {
        device = null; rate = sampleRate; // default
        if (Microphone.devices.Length == 0) return false;

        device = Microphone.devices[0];
        Microphone.GetDeviceCaps(device, out int min, out int max);

        // STT 친화적으로 16k 우선
        int[] prefs = { 16000, 24000, 44100, 48000 };
        if (!(min == 0 && max == 0))
        {
            foreach (var p in prefs)
            {
                bool okMin = (min == 0) || (p >= min);
                bool okMax = (max == 0) || (p <= max);
                if (okMin && okMax) { rate = p; break; }
            }
            if (rate < min || (max > 0 && rate > max))
                rate = (max > 0) ? Mathf.Clamp(16000, min, max) : 16000;
        }
        else
        {
            rate = 16000; // 캡 정보 없으면 16k
        }

        return true;
    }

    void StartRecord()
    {
        if (ws == null || ws.State != WebSocketState.Open)
        {
            Log("WS not connected — press SessionStart first.");
            return;
        }

        if (!PickMicAndRate(out micDevice, out sampleRate))
        {
            Log("⚠️ No microphone devices found");
            return;
        }

        Log($"Recording start → dev='{micDevice}', rate={sampleRate}");
        recording = Microphone.Start(micDevice, false, maxSeconds, sampleRate);
        isRecording = true;
        state = TurnState.Recording;
        SetBtn("Stop", true,recordingIcon);

        StartCoroutine(WaitMicReady());
    }

    System.Collections.IEnumerator WaitMicReady()
    {
        int safety = 0;
        while (Microphone.GetPosition(micDevice) <= 0 && safety++ < 100)
            yield return new WaitForSeconds(0.02f);

        int pos = Microphone.GetPosition(micDevice);
        if (pos <= 0)
        {
            Log("❌ Mic failed to start (position=0)");
            isRecording = false;
            state = TurnState.Idle;
            SetBtn("Record", true,idleIcon);
            yield break;
        }

        if (enableRmsLog) levelCo = StartCoroutine(LogMicLevel());
    }

    System.Collections.IEnumerator LogMicLevel()
    {
        var tmp = new float[1024];
        while (isRecording && recording != null)
        {
            int p = Microphone.GetPosition(micDevice);
            if (p > tmp.Length)
            {
                recording.GetData(tmp, p - tmp.Length);
                float rms = 0f; for (int i = 0; i < tmp.Length; i++) rms += tmp[i] * tmp[i];
                rms = Mathf.Sqrt(rms / tmp.Length);
                Log($"🎙 RMS={rms:0.000}");
            }
            yield return new WaitForSeconds(0.2f);
        }
    }

    async void StopRecordAndSend()
    {
        if (levelCo != null) { StopCoroutine(levelCo); levelCo = null; }

        int pos = Microphone.GetPosition(micDevice);
        Microphone.End(micDevice);
        isRecording = false;

        if (pos <= 0)
        {
            Log("Recording failed or no data");
            state = TurnState.Idle;
            SetBtn("Record", true,idleIcon);
            return;
        }

        // Trim
        var samples = new float[pos * recording.channels];
        recording.GetData(samples, 0);
        var clip = AudioClip.Create("clip", pos, recording.channels, sampleRate, false);
        clip.SetData(samples, 0);
        recording = clip;

        if (ws == null || ws.State != WebSocketState.Open)
        {
            Log("WS not connected");
            state = TurnState.Idle;
            SetBtn("Record", true,idleIcon);
            return;
        }

        // 이번 턴 상태 초기화
        headerParsed = false;
        carry = Array.Empty<byte>();
        ackTcs = new TaskCompletionSource<bool>();
        doneTcs = new TaskCompletionSource<bool>();

        state = TurnState.Sending;
        
        SetBtn("Sending…", false,recordingIcon);
        Log($"Recording finished: {pos} samples @ {sampleRate}Hz → sending to server");

        // (선택) 타임아웃
        turnDeadline = Time.time + 30f;

        await SendTurnOverWS(recording);
        // 버튼/상태 복귀는 done 이벤트에서 처리
    }

    async Task SendTurnOverWS(AudioClip clip)
    {
        try
        {
            byte[] wavBytes = WavEncoder.FromAudioClip(clip);

            // 1) start
            var startMsg = Encoding.UTF8.GetBytes("{\"type\":\"start\",\"ct\":\"audio/wav\"}");
            await ws.SendAsync(new ArraySegment<byte>(startMsg), WebSocketMessageType.Text, true, wsCts?.Token ?? CancellationToken.None);

            // 1-1) ACK 대기 (최대 3초, 실패해도 진행)
            var ackTask = ackTcs?.Task ?? Task.CompletedTask;
            var ackTimeout = Task.Delay(TimeSpan.FromSeconds(3));
            var ackWon = await Task.WhenAny(ackTask, ackTimeout);
            if (ackWon == ackTask) Log("[WS] ack received (client)");
            else Log("⚠️ ack timeout — continue anyway");

            // 2) audio
            await ws.SendAsync(new ArraySegment<byte>(wavBytes), WebSocketMessageType.Binary, true, wsCts?.Token ?? CancellationToken.None);

            // 3) eof
            var eofMsg = Encoding.UTF8.GetBytes("{\"type\":\"eof\"}");
            await ws.SendAsync(new ArraySegment<byte>(eofMsg), WebSocketMessageType.Text, true, wsCts?.Token ?? CancellationToken.None);
        }
        catch (Exception e)
        {
            Log("WS send error: " + e.Message);
            state = TurnState.Idle;
            SetBtn("Record", true,idleIcon);
            ackTcs?.TrySetException(e);
            doneTcs?.TrySetException(e);
        }
    }

    // ================= Receive Loop =================
    async Task ReceiveLoop()
    {
        var buf = new byte[8192];
        try
        {
            while (ws != null && ws.State == WebSocketState.Open)
            {
                WebSocketReceiveResult res;
                using (var ms = new MemoryStream())
                {
                    do
                    {
                        res = await ws.ReceiveAsync(new ArraySegment<byte>(buf), wsCts.Token);
                        if (res.MessageType == WebSocketMessageType.Close) return;

                        ms.Write(buf, 0, res.Count);
                    } while (!res.EndOfMessage);

                    var data = ms.ToArray();
                    if (res.MessageType == WebSocketMessageType.Text)
                    {
                        string txt = Encoding.UTF8.GetString(data);
                        WsMsg msg = null;
                        try { msg = JsonUtility.FromJson<WsMsg>(txt); } catch { /* ignore */ }

                        if (msg != null && msg.type == "ack")
                        {
                            LogUI($"[WS] ack (session={msg.session_id})");
                            ackTcs?.TrySetResult(true);
                        }
                        else if (msg != null && msg.type == "done")
                        {
                            LogUI($"[WS] done (segments={msg.segments})");
                            headerParsed = false;
                            carry = Array.Empty<byte>();
                            doneTcs?.TrySetResult(true);

                            state = TurnState.Idle; // 다음 턴 가능
                            SetBtn("Record", true,idleIcon);
                            turnDeadline = 0f;
                        }
                        else if (msg != null && msg.type == "stt")               
                        {
                            LogUI($"[STT] {msg.text}");
                            AppendChat(UserLine(msg.text));
                        }
                        else if (msg != null && msg.type == "llm_segment")      
                        {
                            // seq/turn_id 있으면 같이 출력해도 됨
                            if (msg.seq > 0) AppendChat(AiLine($"[{msg.seq}] {msg.text}"));
                            else AppendChat(AiLine(msg.text));
                        }
                        else
                        {
                            LogUI("[WS text] " + txt);
                        }
                    }
                    else if (res.MessageType == WebSocketMessageType.Binary)
                    {
                        var chunk = data;
                        if (chunk.Length == 0) return;

                        if (!headerParsed)
                        {
                            var combined = new byte[carry.Length + chunk.Length];
                            Buffer.BlockCopy(carry, 0, combined, 0, carry.Length);
                            Buffer.BlockCopy(chunk, 0, combined, carry.Length, chunk.Length);

                            if (TryParseWavHeader(combined, out int dataStart, out int channels, out int sr))
                            {
                                headerParsed = true;
                                player.Init(channels, sr, bufferSeconds: 10);

                                if (dataStart >= 0 && combined.Length > dataStart)
                                {
                                    int pcmLen = combined.Length - dataStart;
                                    var firstPcm = new byte[pcmLen];
                                    Buffer.BlockCopy(combined, dataStart, firstPcm, 0, pcmLen);
                                    player.PushPcm16(firstPcm);
                                }
                                carry = Array.Empty<byte>();
                            }
                            else
                            {
                                carry = combined; // 헤더 조각 대기
                            }
                        }
                        else
                        {
                            player.PushPcm16(chunk); // 순수 PCM
                        }
                    }
                }
            }
        }
        catch (OperationCanceledException) { /* normal on close */ }
        catch (Exception e)
        {
            Log("[WS recv] " + e.Message);
        }
    }

    // ================= WAV Header Parser =================
    private bool TryParseWavHeader(byte[] bytes, out int dataStart, out int channels, out int sampleRate)
    {
        dataStart = -1; channels = 1; sampleRate = 16000;
        try
        {
            if (bytes.Length < 44) return false;
            if (Encoding.ASCII.GetString(bytes, 0, 4) != "RIFF") return false;
            if (Encoding.ASCII.GetString(bytes, 8, 4) != "WAVE") return false;

            int offset = 12;
            while (offset + 8 <= bytes.Length)
            {
                string chunkId = Encoding.ASCII.GetString(bytes, offset, 4);
                int chunkSize = BitConverter.ToInt32(bytes, offset + 4);
                offset += 8;

                if (chunkId == "fmt ")
                {
                    if (offset + 16 > bytes.Length) return false;
                    short audioFormat = BitConverter.ToInt16(bytes, offset + 0);
                    channels = BitConverter.ToInt16(bytes, offset + 2);
                    sampleRate = BitConverter.ToInt32(bytes, offset + 4);
                    short bitsPerSample = BitConverter.ToInt16(bytes, offset + 14);
                    if (audioFormat != 1 || bitsPerSample != 16) return false; // PCM16만 지원
                    offset += chunkSize;
                }
                else if (chunkId == "data")
                {
                    dataStart = offset;
                    return true;
                }
                else
                {
                    offset += chunkSize;
                }
            }
        }
        catch { }
        return false;
    }

    // ================= Utils =================
    string ExtractValue(string json, string key)
    {
        int i = json.IndexOf($"\"{key}\"", StringComparison.Ordinal);
        if (i < 0) return null;
        int colon = json.IndexOf(':', i);
        int q1 = json.IndexOf('"', colon + 1);
        int q2 = json.IndexOf('"', q1 + 1);
        return json.Substring(q1 + 1, q2 - q1 - 1);
    }

    void SetBtn(string label, bool interactable, Sprite newSprite)
    {
        ui?.Post(_ =>
        {
            var t = btnRecordToggle ? btnRecordToggle.GetComponentInChildren<TMP_Text>() : null;
            if (t) t.text = label;
            if (btnRecordToggle)
            {
                btnRecordToggle.interactable = interactable;
                // 버튼 배경 이미지 변경
                var img = btnRecordToggle.GetComponent<Image>();
                if (img && newSprite != null) img.sprite = newSprite;
            }
        }, null);
    }

    void Log(string m) { Debug.Log(m); if (txtLog) txtLog.text = m; }
    void LogUI(string m) { ui?.Post(_ => Log(m), null); }
    
    void ClearChat()
    {
        ui?.Post(_ =>
        {
            _lines.Clear();   // 저장된 대화 큐 초기화
            _sb.Clear();      // StringBuilder 초기화
            if (chatText) chatText.text = "";  // UI 텍스트 클리어
            if (scroll) scroll.verticalNormalizedPosition = 1f; // 스크롤 최상단으로

            Log("Chat cleared.");
        }, null);
    }



}

