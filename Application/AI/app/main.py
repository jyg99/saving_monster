# app/main.py
import json, uuid, time, traceback, re, logging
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
from app.insight import router as insight_router
from app.weekly import router as weekly_router
from app.montly import router as montly_router
from app.tx_classify import router as tx_classify_router

from langchain_core.callbacks import BaseCallbackHandler
from langchain_core.prompts import ChatPromptTemplate
from langchain_core.chat_history import InMemoryChatMessageHistory
from langchain_core.runnables.history import RunnableWithMessageHistory
from langchain_core.output_parsers import StrOutputParser
from langchain_openai import ChatOpenAI

# ---------------------------
# Logger (uvicorn.error로 합류)
# ---------------------------
logger = logging.getLogger("uvicorn.error")

# ---------------------------
# App & CORS
# ---------------------------
app = FastAPI(title="Voice Chatbot (LangChain Streaming + RAG + TTS)")
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_methods=["*"],
    allow_headers=["*"],
    allow_credentials=False,
)
app.include_router(insight_router, prefix="/api/AI")
app.include_router(weekly_router, prefix="/api/AI")
app.include_router(montly_router, prefix="/api/AI")
app.include_router(tx_classify_router, prefix="/api/AI")

# session scoped store
session_user_states: dict[str, dict] = {}

# ---------------------------
# Debug prompt logger
# ---------------------------
class PromptDumpHandler(BaseCallbackHandler):
    def on_chat_model_start(self, serialized, messages, **kwargs):
        logger.info("===== FINAL PROMPT =====")
        for run_idx, run_msgs in enumerate(messages):
            if len(messages) > 1:
                logger.info(f"--- RUN {run_idx + 1} ---")
            for m in run_msgs:
                role = getattr(m, "type", getattr(m, "role", ""))
                logger.info("[%s]\n%s\n", role.upper(), m.content)
        logger.info("========================")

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
prompt = ChatPromptTemplate.from_messages([
    ("system", "{system_prompt}"),
    ("human", "{input}"),
])

client = OpenAI(api_key=settings.OPENAI_API_KEY, base_url=settings.OPENAI_API_BASE)

llm = ChatOpenAI(
    model="gpt-4o-mini",
    temperature=1.0,
    max_tokens=160,
    streaming=True,
    openai_api_key=settings.OPENAI_API_KEY,
    openai_api_base=settings.OPENAI_API_BASE,
)
base_chain = prompt | llm | StrOutputParser()

session_histories = defaultdict(InMemoryChatMessageHistory)
def get_session_history(session_id: str): return session_histories[session_id]
chat_with_history_stream = RunnableWithMessageHistory(
    base_chain,
    get_session_history,
    input_messages_key="input",
    history_messages_key="history",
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
            cid = wav_bytes[i:i+4]
            sz = int.from_bytes(wav_bytes[i+4:i+8], "little", signed=False)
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
            cut = m.end()
            candidate = joined[:cut].strip()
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
# Health & Session endpoints
# ---------------------------
@app.get("/api/AI/health")
def health():
    logger.info("[HTTP] GET /api/AI/health")
    return {"ok": True}

@app.post("/api/AI/sessions")
def start_session(payload: dict | None = Body(None), session_id: str | None = Query(None)):
    sid = session_id or str(uuid.uuid4())
    _ = session_histories[sid]
    user_state = (payload or {}).get("userState")
    if user_state:
        session_user_states[sid] = user_state
        logger.info("[HTTP] POST /api/AI/sessions sid=%s (with userState)", sid)
    else:
        logger.info("[HTTP] POST /api/AI/sessions sid=%s", sid)
    return {"session_id": sid}

@app.delete("/api/AI/sessions/{session_id}")
def end_session(session_id: str):
    hist_removed = session_histories.pop(session_id, None) is not None
    state_removed = session_user_states.pop(session_id, None) is not None
    logger.info("[HTTP] DELETE /api/AI/sessions/%s removed_hist=%s removed_state=%s",
                session_id, hist_removed, state_removed)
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
        logger.info("[TIMER/%s] %s: +%dms  total=%dms", self.tag, name, step, total)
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
            logger.info("[WS %s] turn start (session=%s)", turn_id, session_id)

            # 1) start 수신
            try:
                msg = await websocket.receive_text()
            except Exception:
                logger.info("[WS %s] client closed before start", turn_id)
                break

            try:
                start = json.loads(msg)
            except Exception:
                await websocket.send_text(json.dumps({"type":"error", "error":"invalid_json"}))
                logger.warning("[WS %s] invalid_json", turn_id)
                continue

            t = start.get("type")
            if t == "bye":
                logger.info("[WS %s] got bye", turn_id)
                break
            if t != "start":
                await websocket.send_text(json.dumps({"type":"error","error":"expected_start"}))
                logger.warning("[WS %s] expected_start (got %s)", turn_id, t)
                continue

            ct = (start.get("ct") or "audio/wav").split(";")[0].strip()
            if ct not in ALLOWED_CT:
                await websocket.send_text(json.dumps({"type":"error","error":f"unsupported_content_type: {ct}"}))
                logger.warning("[WS %s] unsupported ct=%s", turn_id, ct)
                continue

            await websocket.send_text(json.dumps({"type":"ack","session_id":session_id}))
            logger.info("[WS %s] ack sent (ct=%s)", turn_id, ct)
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
            logger.info("[WS %s] audio recv: %d bytes", turn_id, len(audio_bytes))
            tm.lap("audio recv")

            # 3) STT
            ext = CT_TO_EXT.get(ct, "wav")
            filename = f"speech.{ext}"
            user_text = await anyio.to_thread.run_sync(stt_transcribe_bytes, audio_bytes, filename)
            logger.info("[STT %s] '%s'", turn_id, _short(user_text))
            tm.lap("STT")

            await websocket.send_text(json.dumps({
                "type": "stt",
                "text": user_text,
            }))

            # 히스토리(최근 4턴)
            hist = session_histories[session_id]
            hist.add_user_message(user_text)
            hist.messages = hist.messages[-4:]

            # 4) RAG + 시스템 프롬프트
            rag_ctx = ""
            try:
                rag_ctx = await anyio.to_thread.run_sync(rag_service.build_context, user_text)
            except Exception as e:
                logger.warning("[RAG/WARN %s] %s", turn_id, e)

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
            system_prompt = build_system_prompt(user_state_text, rag_ctx, state_obj["stage"])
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
                        config={
                            "configurable": {"session_id": session_id},
                            "callbacks": [PromptDumpHandler()],  # 필요시 제거
                        },
                    )
                    def delta_iter():
                        nonlocal first
                        for piece in stream_iter:
                            if piece and first:
                                first = False
                                logger.info("[LLM %s] first_token_latency_ms=%d",
                                            turn_id, int((time.perf_counter()-llm_start)*1000))
                            yield piece
                    for segment in coalesce_with_warmup(
                        _sentences_from_stream(delta_iter(), flush_chars=10**9),
                        min_first=80, min_next=180,
                    ):
                        segment = (segment or "").strip()
                        if not segment: continue
                        all_segments.append(segment)
                        anyio.from_thread.run(seg_send.send, segment)
                        logger.info("[LLM %s] seg#%d queued (%dc)",
                                    turn_id, len(all_segments), len(segment))
                finally:
                    anyio.from_thread.run(seg_send.aclose)

            async def tts_prefetcher():
                async with seg_recv:
                    async for segment in seg_recv:
                        try:
                            await websocket.send_text(json.dumps({
                                "type": "llm_segment",
                                "text": segment,
                            }))
                        except Exception as e:
                            logger.warning("[WS %s] failed to send llm_segment: %s", turn_id, e)

                        tts_s = time.perf_counter()
                        wav_bytes = await anyio.to_thread.run_sync(tts_render_wav_bytes, segment)
                        tts_e = time.perf_counter()
                        logger.info("[TTS %s] +%dms bytes=%d '%s'",
                                    turn_id, int((tts_e - tts_s) * 1000), len(wav_bytes), _short(segment))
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
                                logger.info("[WS %s] client disconnected (state)", turn_id)
                                await aud_send.aclose()
                                break
                            data = wav_chunk if first_chunk else wav_chunk[_wav_data_offset(wav_chunk):]
                            try:
                                await websocket.send_bytes(data)
                            except Exception as e:
                                logger.warning("[WS %s] send aborted: %s", turn_id, type(e).__name__)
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
            logger.info("[LLM %s] final_text='%s' total_segments=%d",
                        turn_id, _short(final_text, 200), len(all_segments))

            try:
                await websocket.send_text(json.dumps({"type": "done", "segments": len(all_segments)}))
                logger.info("[WS %s] done sent (segments=%d)", turn_id, len(all_segments))
                tm.lap("done sent")
            except Exception as e:
                logger.warning("[WS %s] failed to send done: %s", turn_id, e)

    except WebSocketDisconnect:
        logger.info("[WS] client disconnected")
    except Exception as e:
        logger.error("[WS/ERROR] %s", str(e), exc_info=True)
    finally:
        try:
            await websocket.close()
        except Exception:
            pass
from fastapi.requests import Request
from fastapi.responses import JSONResponse
from fastapi.exceptions import RequestValidationError

@app.exception_handler(RequestValidationError)
async def validation_exception_handler(request: Request, exc: RequestValidationError):
    body = await request.json()
    print("❌ Validation error body:", body)
    print("❌ Validation error detail:", exc.errors())
    return JSONResponse(
        status_code=422,
        content={"detail": exc.errors(), "body": body},
    )