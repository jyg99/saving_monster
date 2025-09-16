import json, uuid, time, traceback, re
from collections import defaultdict

from fastapi import FastAPI, WebSocket, WebSocketDisconnect, Query, Body
from fastapi.middleware.cors import CORSMiddleware
from starlette.websockets import WebSocketState

import anyio
from openai import OpenAI

from app.core.config import settings

from app.prompt import build_system_prompt
from app.user_state import calc_user_state, build_user_state_text
from app.rag import rag_service

from langchain_core.callbacks import BaseCallbackHandler
from langchain_core.prompts import ChatPromptTemplate
from langchain_core.chat_history import InMemoryChatMessageHistory
from langchain_core.runnables.history import RunnableWithMessageHistory
from langchain_core.output_parsers import StrOutputParser
from langchain_openai import ChatOpenAI

# ---------------------------
# App & CORS
# ---------------------------
app = FastAPI(title="Voice Chatbot (LangChain Streaming + RAG + TTS)")
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"], allow_methods=["*"], allow_headers=["*"], allow_credentials=False,
)

session_user_states: dict[str, dict] = {}

# ---------------------------
# Debug prompt logger
# ---------------------------
class PromptDumpHandler(BaseCallbackHandler):
    def on_chat_model_start(self, serialized, messages, **kwargs):
        print("\n===== FINAL PROMPT =====")
        for run_idx, run_msgs in enumerate(messages):
            if len(messages) > 1:
                print(f"--- RUN {run_idx + 1} ---")
            for m in run_msgs:
                role = getattr(m, "type", getattr(m, "role", ""))
                print(f"[{role.upper()}]\n{m.content}\n")
        print("========================\n")

# ---------------------------
# MIME / ext
# ---------------------------
CT_TO_EXT = {
    "audio/wav": "wav", "audio/wave": "wav", "audio/webm": "webm",
    "audio/mpeg": "mp3", "audio/mp3": "mp3", "audio/mp4": "mp4",
    "audio/x-m4a": "m4a", "audio/m4a": "m4a", "audio/ogg": "ogg", "audio/oga": "oga",
}
ALLOWED_CT = set(CT_TO_EXT.keys())

# ---------------------------
# LLM & OpenAI client
# ---------------------------
prompt = ChatPromptTemplate.from_messages([("system", "{system_prompt}"), ("human", "{input}")])

client = OpenAI(api_key=settings.OPENAI_API_KEY, base_url=settings.OPENAI_API_BASE)

llm = ChatOpenAI(
    model="gpt-4o-mini", temperature=1.0, max_tokens=160, streaming=True,
    openai_api_key=settings.OPENAI_API_KEY, openai_api_base=settings.OPENAI_API_BASE,
)
base_chain = prompt | llm | StrOutputParser()

session_histories = defaultdict(InMemoryChatMessageHistory)
def get_session_history(session_id: str): return session_histories[session_id]
chat_with_history_stream = RunnableWithMessageHistory(
    base_chain, get_session_history, input_messages_key="input", history_messages_key="history",
)

# ---------------------------
# TTS
# ---------------------------
TTS_DEFAULTS = {
    "model": "gpt-4o-mini-tts",
    "voice": "sage",
    "response_format": "wav",
    "speed": 1.3,
    "instructions": (
        "한국어로, 애니메이션 마스코트 같은 ‘살아있는’ 캐릭터 톤. "
        "맑고 약간 높은 음색, 밝은 에너지, 짧은 숨 고르기와 미세한 미소가 느껴지게. "
        "문장마다 자연스러운 억양 변화는 주되 과장하지 말 것. "
        "문장 끝은 평서형 억양 유지(질문이 아닐 땐 상승 금지). "
        "의성어·감탄사는 아주 가끔만 사용. 속도와 음색은 전체 내내 일정하게. 숫자는 한글로 읽어."
    ),
}
def tts_render_wav_bytes(text: str) -> bytes:
    with client.audio.speech.with_streaming_response.create(
        model=TTS_DEFAULTS["model"],
        voice=TTS_DEFAULTS["voice"],
        input=text,
        response_format=TTS_DEFAULTS["response_format"],
        speed=TTS_DEFAULTS["speed"],
        instructions=TTS_DEFAULTS.get("instructions"),
    ) as tts_ctx:
        return b"".join(tts_ctx.iter_bytes())

def _wav_data_offset(wav_bytes: bytes) -> int:
    try:
        if len(wav_bytes) < 44: return 44
        if wav_bytes[0:4] != b"RIFF" or wav_bytes[8:12] != b"WAVE": return 44
        i, n = 12, len(wav_bytes)
        while i + 8 <= n:
            cid = wav_bytes[i:i+4]; sz = int.from_bytes(wav_bytes[i+4:i+8], "little", signed=False)
            i += 8
            if cid == b"fmt ":
                i += sz
            elif cid == b"data":
                return i
            else:
                i += sz
        return 44
    except Exception:
        return 44

# ---------------------------
# Streaming helpers
# ---------------------------
def _short(s: str, n: int = 120) -> str:
    s = (s or "").replace("\n", "\\n")
    return s if len(s) <= n else s[:n] + "…"

_SENT_END  = re.compile(r'[\.!\?]+|\n+|[。！？]+')
_ENUM_ONLY = re.compile(r'^\s*(?:\d+[.)]|[•\-–—])\s*$')
_MD_LINE   = re.compile(r'^\s*(?:\d+[\.)]|[-•*#]+)\s*')

def _sentences_from_stream(delta_iter, flush_chars: int = 10**9):
    buf, acc = [], 0
    for delta in delta_iter:
        if not delta: continue
        buf.append(delta); acc += len(delta)
        joined = ''.join(buf)
        m = _SENT_END.search(joined)
        while m:
            cut = m.end(); candidate = joined[:cut].strip()
            if _ENUM_ONLY.match(candidate): break
            if candidate: yield candidate
            joined = joined[cut:]; buf = [joined]; acc = len(joined)
            m = _SENT_END.search(joined)
        if acc >= flush_chars and joined.strip():
            yield joined.strip(); buf, acc = [], 0
    tail = ''.join(buf).strip()
    if tail: yield tail

def debulletize(text: str) -> str:
    text = re.sub(r'\*\*(.*?)\*\*', r'\1', text)
    lines = [_MD_LINE.sub('', ln).strip() for ln in text.splitlines()]
    s = ' '.join([ln for ln in lines if ln])
    return re.sub(r'\s{2,}', ' ', s).strip()

def coalesce_with_warmup(sent_iter, min_first: int = 80, min_next: int = 180):
    first, target, buf, total = True, min_first, [], 0
    end_tokens = ('.', '?', '!', '。', '！', '？', '요.', '다.')
    for s in sent_iter:
        if not s: continue
        s = debulletize(s)
        if not s: continue
        buf.append(s); total += len(s)
        if total >= target or s.endswith(end_tokens):
            yield ' '.join(buf); buf, total = [], 0
            if first: first, target = False, min_next
    if buf: yield ' '.join(buf)

# ---------------------------
# STT (Whisper)
# ---------------------------
def stt_transcribe_bytes(data: bytes, filename: str | None = None) -> str:
    import io as _io
    buf = _io.BytesIO(data); buf.name = filename or "audio.webm"
    tr = client.audio.transcriptions.create(model="whisper-1", file=buf, language="ko")
    return tr.text
# ---------------------------
# STT (Clova CSR)
# ---------------------------

# def stt_transcribe_bytes(data: bytes, filename: str | None = None) -> str:
#   """
#   NAVER CLOVA Speech Recognition (CSR) 동기 STT.
#   - bytes를 그대로 전송 (WAV/WEBM/MP3 등) -> Content-Type: application/octet-stream
#   - 언어는 settings.NCP_CLOVA_LANG (기본 Kor)
#   참고: https://api.ncloud-docs.com/docs/ai-application-service-csr-stt
#   """
#   url = settings.NCP_CLOVA_STT_URL
#   params = {"lang": settings.NCP_CLOVA_LANG}  # Kor|Eng|Jpn|Chn
#   headers = {
#     "X-NCP-APIGW-API-KEY-ID": settings.NCP_CLOVA_API_KEY_ID,
#     "X-NCP-APIGW-API-KEY": settings.NCP_CLOVA_API_KEY,
#     "Content-Type": "application/octet-stream",
#   }

  # 타임아웃: (연결 5초, 읽기 60초)
  # resp = requests.post(url, params=params, headers=headers, data=data,
  #                      timeout=(5, 60))
  # resp.raise_for_status()
  #
  # # CSR 응답은 보통 {"text":"..."} JSON 이거나 평문 문자열.
  # try:
  #   j = resp.json()
  #   text = j.get("text", "")
  #   if not text:
  #     text = resp.text.strip()
  # except ValueError:
  #   text = resp.text.strip()
  #
  # # 디버깅 로그
  # print(f"[STT/CLOVA] status={resp.status_code} len={len(text)}")
  # return text


# ---------------------------
# Session endpoints (Unity에서 사용)
# ---------------------------
@app.get("/api/AI/health")
def health(): return {"ok": True}

@app.post("/api/AI/sessions")
def start_session(payload: dict | None = Body(None),session_id: str | None = Query(None)):
    sid = session_id or str(uuid.uuid4())
    _ = session_histories[sid]
    user_state = (payload or {}).get("userState")
    if user_state:
        session_user_states[sid] = user_state
    return {"session_id": sid}

@app.delete("/api/AI/sessions/{session_id}")
def end_session(session_id: str):
  hist_removed = session_histories.pop(session_id, None) is not None
  state_removed = session_user_states.pop(session_id, None) is not None
  return {"ended": hist_removed or state_removed, "session_id": session_id}

# ---------------------------
# WS endpoint (고정 연결, 여러 턴)
# ---------------------------
class StepTimer:
    def __init__(self, tag="TURN"):
        self.tag = tag
        self.t0 = time.perf_counter()
        self.t = self.t0
    def lap(self, name):
        now = time.perf_counter()
        step = int((now - self.t) * 1000)
        total = int((now - self.t0) * 1000)
        print(f"[TIMER/{self.tag}] {name}: +{step}ms  total={total}ms")
        self.t = now

@app.websocket("/api/AI/ws/voice")
async def ws_voice(websocket: WebSocket):
    await websocket.accept()
    q = dict(websocket.query_params)
    session_id = q.get("session_id") or str(uuid.uuid4())
    _ = session_histories[session_id]

    try:
        while True:
            turn_id = uuid.uuid4().hex[:6]
            tm = StepTimer(tag=turn_id)
            print(f"[WS {turn_id}] turn start (session={session_id})")

            # 1) start 수신
            try:
                msg = await websocket.receive_text()
            except Exception:
                print(f"[WS {turn_id}] client closed before start")
                break

            try:
                start = json.loads(msg)
            except Exception:
                await websocket.send_text(json.dumps({"type":"error", "error":"invalid_json"}))
                print(f"[WS {turn_id}] invalid_json")
                continue

            t = start.get("type")
            if t == "bye":
                print(f"[WS {turn_id}] got bye")
                break
            if t != "start":
                await websocket.send_text(json.dumps({"type":"error","error":"expected_start"}))
                print(f"[WS {turn_id}] expected_start (got {t})")
                continue

            ct = (start.get("ct") or "audio/wav").split(";")[0].strip()
            if ct not in ALLOWED_CT:
                await websocket.send_text(json.dumps({"type":"error","error":f"unsupported_content_type: {ct}"}))
                print(f"[WS {turn_id}] unsupported ct={ct}")
                continue

            await websocket.send_text(json.dumps({"type":"ack","session_id":session_id}))
            print(f"[WS {turn_id}] ack sent (ct={ct})")
            tm.lap("ack")

            # 2) 오디오 수신
            audio_buf = bytearray()
            while True:
                incoming = await websocket.receive()
                if "bytes" in incoming and incoming["bytes"] is not None:
                    audio_buf.extend(incoming["bytes"])
                elif "text" in incoming and incoming["text"]:
                    try:
                        ev = json.loads(incoming["text"])
                        if ev.get("type") == "eof":
                            break
                    except Exception:
                        pass
            audio_bytes = bytes(audio_buf)
            print(f"[WS {turn_id}] audio recv: {len(audio_bytes)} bytes")
            tm.lap("audio recv")

            # 3) STT
            ext = CT_TO_EXT.get(ct, "wav")
            filename = f"speech.{ext}"
            user_text = await anyio.to_thread.run_sync(stt_transcribe_bytes, audio_bytes, filename)
            print(f"[STT {turn_id}] '{_short(user_text)}'")
            tm.lap("STT")

            # 히스토리(최근 4턴)
            hist = session_histories[session_id]
            hist.add_user_message(user_text)
            hist.messages = hist.messages[-4:]

            # 4) RAG + 시스템 프롬프트
            rag_ctx = ""
            try:
                rag_ctx = await anyio.to_thread.run_sync(rag_service.build_context, user_text)
            except Exception as e:
                print(f"[RAG/WARN {turn_id}] {e}")

            state_payload = session_user_states.get(session_id) or {}
            ws_user_state = start.get("userState")
            if ws_user_state:
              session_user_states[session_id] = ws_user_state
              state_payload = ws_user_state

            state_obj = calc_user_state(state_payload)
            user_state_text = build_user_state_text(
                state_obj,
                state_obj["today"],
                state_obj["monthly_budget"],
                state_obj["monthly_spend"],
                state_obj["y_daily_budget"],
                state_obj["y_daily_spend"],
                state_obj["y_cash"],
                state_obj["daily_spend"],
            )
            system_prompt = build_system_prompt(user_state_text, rag_ctx,
                                                state_obj["stage"])
            tm.lap("RAG + prompt")

            # 5) LLM→세그먼트→TTS→WS 송출
            seg_send, seg_recv = anyio.create_memory_object_stream(3)
            aud_send, aud_recv = anyio.create_memory_object_stream(3)
            all_segments: list[str] = []

            def llm_worker():
                llm_start = time.perf_counter()
                first = True
                try:
                    stream_iter = chat_with_history_stream.stream(
                        {"input": user_text, "system_prompt": system_prompt},
                        config={"configurable": {"session_id": session_id},
                                "callbacks": [PromptDumpHandler()]},  # 시끄러우면 콜백 제거
                    )
                    def delta_iter():
                        nonlocal first
                        for piece in stream_iter:
                            if piece and first:
                                first = False
                                print(f"[LLM {turn_id}] first_token_latency_ms={int((time.perf_counter()-llm_start)*1000)}")
                            yield piece
                    for segment in coalesce_with_warmup(
                        _sentences_from_stream(delta_iter(), flush_chars=10**9),
                        min_first=80, min_next=180,
                    ):
                        segment = (segment or "").strip()
                        if not segment: continue
                        all_segments.append(segment)
                        anyio.from_thread.run(seg_send.send, segment)
                        print(
                          f"[LLM {turn_id}] seg#{len(all_segments)} queued ({len(segment)}c)")
                finally:
                    anyio.from_thread.run(seg_send.aclose)

            async def tts_prefetcher():
                async with seg_recv:
                    async for segment in seg_recv:
                      tts_s = time.perf_counter()
                      wav_bytes = await anyio.to_thread.run_sync(
                      tts_render_wav_bytes, segment)
                      tts_e = time.perf_counter()
                      print(
                        f"[TTS {turn_id}] +{int((tts_e - tts_s) * 1000)}ms bytes={len(wav_bytes)} '{_short(segment)}'")

                      await aud_send.send(wav_bytes)
                await aud_send.aclose()

            async with aud_recv:
                async with anyio.create_task_group() as tg:
                    tg.start_soon(anyio.to_thread.run_sync, llm_worker)
                    tg.start_soon(tts_prefetcher)

                    first_chunk = True
                    try:
                        async for wav_chunk in aud_recv:
                            if websocket.client_state != WebSocketState.CONNECTED:
                                print(f"[WS {turn_id}] client disconnected (state)")
                                await aud_send.aclose()
                                break
                            data = wav_chunk if first_chunk else wav_chunk[_wav_data_offset(wav_chunk):]
                            try:
                                await websocket.send_bytes(data)
                            except Exception as e:
                                print(f"[WS {turn_id}] send aborted: {type(e).__name__}")
                                await aud_send.aclose()
                                tg.cancel_scope.cancel()
                                break
                            if first_chunk:
                                tm.lap("first audio chunk sent")
                                first_chunk = False
                    finally:
                        tg.cancel_scope.cancel()

            tm.lap("stream finished")

            # 6) 저장 + done
            final_text = " ".join(all_segments).strip() if all_segments else "[voice-streamed]"
            session_histories[session_id].add_ai_message(final_text)
            print(
              f"[LLM {turn_id}] final_text='{_short(final_text, 200)}' total_segments={len(all_segments)}")

            try:
                await websocket.send_text(json.dumps({"type": "done", "segments": len(all_segments)}))
                print(f"[WS {turn_id}] done sent (segments={len(all_segments)})")
                tm.lap("done sent")
            except Exception as e:
                print(f"[WS {turn_id}] failed to send done: {e}")

    except WebSocketDisconnect:
        print("[WS] client disconnected")
    except Exception as e:
        print("[WS/ERROR]", str(e))
        traceback.print_exc()
    finally:
        try:
            await websocket.close()
        except Exception:
            pass
