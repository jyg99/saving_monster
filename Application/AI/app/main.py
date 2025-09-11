import os
import json
import uuid
import re
import time
import traceback
from collections import defaultdict

from fastapi import FastAPI, UploadFile, HTTPException, Query
from fastapi.responses import StreamingResponse
from fastapi.middleware.cors import CORSMiddleware

import anyio  # ✅ async 파이프라인/큐/스레드 브릿지
from openai import OpenAI
from app.core.config import settings

from langchain_core.prompts import ChatPromptTemplate
from langchain_core.chat_history import InMemoryChatMessageHistory
from langchain_core.runnables.history import RunnableWithMessageHistory
from langchain_core.output_parsers import StrOutputParser
from langchain_openai import ChatOpenAI, OpenAIEmbeddings
from langchain_community.vectorstores import Chroma
from langchain.text_splitter import RecursiveCharacterTextSplitter
from langchain.schema import Document


# ---------------------------
# FastAPI & CORS
# ---------------------------
app = FastAPI(title="Voice Chatbot (LangChain Streaming + RAG + TTS)")

app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_methods=["*"],
    allow_headers=["*"],
    allow_credentials=False,
)

ALLOWED_CT = {
    "audio/webm",
    "audio/wav",
    "audio/wave",
    "audio/mpeg",     # mp3
    "audio/mp3",
    "audio/mp4",
    "audio/x-m4a",
    "audio/m4a",
}


# ---------------------------
# Persona & Style Prompts
# ---------------------------
DIALOGUE_SYSTEM = """너는 '절약몬'이라는 한국어 캐릭터야.
설명문이 아니라 말하듯이 짧게(1~2문장) 대답해.
목록/번호/마크다운(**, -, •, #) 절대 금지. '첫째/둘째/정리하면'도 금지.
문장 끝은 평서형, 마지막에 대화를 잇는 짧은 질문을 1개만 붙여.
숫자는 아라비아 숫자 대신 한글로 말해(예: 3 → 셋)."""

RAG_STYLE = """아래 정보를 참고해 자연스러운 구어체 한 단락으로만 말해.
- 숫자는 말로 읽기(하나/둘/셋).
- 예시가 필요하면 말로 1~2개만 자연스럽게 섞기, 리스트 금지.
- 메타설명/사과 금지. 컨텍스트 내용은 노출하지 말기.
- 한국어로 답변."""

prompt = ChatPromptTemplate.from_messages([
    ("system", DIALOGUE_SYSTEM + "\n\n" + RAG_STYLE),
    ("human", "{input}")
])


# ---------------------------
# OpenAI SDK clients (STT/TTS)
# ---------------------------
client = OpenAI(
    api_key=settings.OPENAI_API_KEY,
    base_url=settings.OPENAI_API_BASE,
)


# ---------------------------
# LangChain LLM (Streaming)
# ---------------------------
llm = ChatOpenAI(
    model="gpt-4o-mini",
    temperature=1.0,        # 필요시 0.7로만 내리면 품질↑
    max_tokens=160,
    streaming=True,
    openai_api_key=settings.OPENAI_API_KEY,
    openai_api_base=settings.OPENAI_API_BASE,
)

base_chain = prompt | llm | StrOutputParser()


# ---------------------------
# Memory (세션별)
# ---------------------------
session_histories = defaultdict(InMemoryChatMessageHistory)

def get_session_history(session_id: str):
    return session_histories[session_id]

chat_with_history_stream = RunnableWithMessageHistory(
    base_chain,
    get_session_history,
    input_messages_key="input",
    history_messages_key="history",
)


# ---------------------------
# RAG 초기화
# ---------------------------
def init_rag():
    docs = []

    faq_path = "data/faqs.json"
    if os.path.exists(faq_path):
        with open(faq_path, "r", encoding="utf-8") as f:
            faqs = json.load(f)
        docs.extend([
            Document(page_content=faq["answer"], metadata={"question": faq["question"], "source": "faq"})
            for faq in faqs
        ])

    rules_path = "data/rag_docs.md"
    if os.path.exists(rules_path):
        with open(rules_path, "r", encoding="utf-8") as f:
            text = f.read()
        docs.append(Document(page_content=text, metadata={"source": "rules"}))

    if not docs:
        raise RuntimeError("RAG 초기화에 사용할 문서가 없습니다.")

    text_splitter = RecursiveCharacterTextSplitter(
        chunk_size=500, chunk_overlap=50, separators=["\n\n", "\n", ".", " "],
    )
    split_docs = text_splitter.split_documents(docs)

    embeddings = OpenAIEmbeddings(
        model="text-embedding-3-large",
        openai_api_key=settings.OPENAI_API_KEY,
        openai_api_base=settings.OPENAI_API_BASE,
    )

    vectordb = Chroma.from_documents(split_docs, embeddings)
    return vectordb

vectordb = init_rag()


# ---------------------------
# TTS 설정 (WAV 스트리밍)
# ---------------------------
TTS_DEFAULTS = {
    "model": "gpt-4o-mini-tts",
    "voice": "sage",
    "response_format": "wav",  # ← WAV로 고정 (Unity 클라이언트는 PCM16 가정)
    "speed": 1.3,
    "instructions": (
        "한국어로, 애니메이션 마스코트 같은 ‘살아있는’ 캐릭터 톤. "
        "맑고 약간 높은 음색, 밝은 에너지, 짧은 숨 고르기와 미세한 미소가 느껴지게. "
        "문장마다 자연스러운 억양 변화는 주되 과장하지 말 것. "
        "문장 끝은 평서형 억양 유지(질문이 아닐 땐 상승 금지). "
        "의성어·감탄사는 아주 가끔만 사용. 속도와 음색은 전체 내내 일정하게."
    )
}

def tts_render_wav_bytes(text: str) -> bytes:
    """
    OpenAI TTS로부터 16-bit PCM WAV를 받아온다.
    (OpenAI의 'wav' 기본은 PCM16로 제공된다는 가정. 만약 포맷이 다르면 Unity 파서가 거부할 수 있음)
    """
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
    """
    간단한 RIFF/WAVE 파서: data 청크 시작 지점 반환.
    실패 시 44(일반 PCM 헤더 크기)로 폴백.
    """
    try:
        if len(wav_bytes) < 44:
            return 44
        if wav_bytes[0:4] != b"RIFF" or wav_bytes[8:12] != b"WAVE":
            return 44
        i = 12
        n = len(wav_bytes)
        while i + 8 <= n:
            cid = wav_bytes[i:i+4]
            sz  = int.from_bytes(wav_bytes[i+4:i+8], "little", signed=False)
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
# 텍스트 전처리 & 문장화
# ---------------------------
def _short(s: str, n: int = 120) -> str:
    s = (s or "").replace("\n", "\\n")
    return s if len(s) <= n else s[:n] + "…"

_SENT_END  = re.compile(r'[\.!\?]+|\n+|[。！？]+')
_ENUM_ONLY = re.compile(r'^\s*(?:\d+[.)]|[•\-–—])\s*$')
_MD_LINE   = re.compile(r'^\s*(?:\d+[\.)]|[-•*#]+)\s*')

def _sentences_from_stream(delta_iter, flush_chars: int = 10**9):
    """
    LLM 문자열 조각을 받아 문장 단위로 잘라 배출.
    flush_chars를 매우 크게 둬서 '중간 플러시'는 사실상 비활성화.
    """
    buf, acc = [], 0
    for delta in delta_iter:
        if not delta:
            continue
        buf.append(delta)
        acc += len(delta)
        joined = ''.join(buf)

        m = _SENT_END.search(joined)
        while m:
            cut = m.end()
            candidate = joined[:cut].strip()

            if _ENUM_ONLY.match(candidate):
                break

            if candidate:
                yield candidate

            joined = joined[cut:]
            buf = [joined]
            acc = len(joined)
            m = _SENT_END.search(joined)

        if acc >= flush_chars and joined.strip():
            yield joined.strip()
            buf, acc = [], 0

    tail = ''.join(buf).strip()
    if tail:
        yield tail

def debulletize(text: str) -> str:
    text = re.sub(r'\*\*(.*?)\*\*', r'\1', text)
    lines = [_MD_LINE.sub('', ln).strip() for ln in text.splitlines()]
    s = ' '.join([ln for ln in lines if ln])
    s = re.sub(r'\s{2,}', ' ', s).strip()
    return s

def coalesce_with_warmup(sent_iter, min_first: int = 80, min_next: int = 180):
    """
    첫 세그먼트는 빠르게(예: 80자), 이후는 안정적으로 길게(예: 180자) 코얼리싱.
    """
    first = True
    target = min_first
    buf, total = [], 0
    end_tokens = ('.', '?', '!', '。', '！', '？', '요.', '다.')

    for s in sent_iter:
        if not s:
            continue
        s = debulletize(s)
        if not s:
            continue

        buf.append(s)
        total += len(s)

        if total >= target or s.endswith(end_tokens):
            yield ' '.join(buf)
            buf, total = [], 0
            if first:
                first = False
                target = min_next

    if buf:
        yield ' '.join(buf)


# ---------------------------
# STT (동기) - async 오프로딩에 적합
# ---------------------------
def stt_transcribe_bytes(data: bytes, filename: str | None = None) -> str:
    import io as _io
    buf = _io.BytesIO(data)
    buf.name = filename or "audio.webm"
    tr = client.audio.transcriptions.create(model="whisper-1", file=buf, language="ko")
    return tr.text


# ---------------------------
# Endpoints
# ---------------------------
@app.get("/health")
def health():
    return {"ok": True}

@app.post("/api/AI/sessions")
def start_session(session_id: str | None = Query(None)):
    sid = session_id or str(uuid.uuid4())
    _ = session_histories[sid]  # 터치하여 생성
    return {"session_id": sid}

@app.delete("/api/AI/sessions/{session_id}")
def end_session(session_id: str):
    if session_id in session_histories:
        session_histories.pop(session_id)
        return {"ended": True, "session_id": session_id}
    return {"ended": False, "reason": "not found", "session_id": session_id}


@app.post("/api/AI/sessions/{session_id}/turns-stream")
async def voice_chat_stream(file: UploadFile, session_id: str):
    # CT 체크
    ct = (file.content_type or "").split(";")[0].strip()
    if ct not in ALLOWED_CT:
        raise HTTPException(status_code=415, detail=f"Unsupported format: {file.content_type}")

    audio_bytes = await file.read()
    filename = file.filename or "audio.bin"

    async def gen():
        try:
            t0 = time.perf_counter()

            # 1) STT (thread offload)
            user_text = await anyio.to_thread.run_sync(stt_transcribe_bytes, audio_bytes, filename)
            t1 = time.perf_counter()
            print(f"[STT] ms={int((t1 - t0) * 1000)} text='{_short(user_text)}' len={len(user_text)}")

            # 히스토리 반영 (최근 N턴만 유지)
            hist = session_histories[session_id]
            hist.add_user_message(user_text)
            hist.messages = hist.messages[-8:]

            # 2) RAG (thread offload; Chroma score=거리, 낮을수록 유사)
            context = "관련 문서 없음"
            try:
                def _search():
                    return vectordb.similarity_search_with_score(user_text, k=2)
                pairs = await anyio.to_thread.run_sync(_search)
                pairs.sort(key=lambda x: x[1] if x[1] is not None else 1e9)
                TH = 0.7
                docs = [d for d, s in pairs if s is not None and s <= TH][:2]
                if docs:
                    context = "\n".join(d.page_content for d in docs)
            except Exception as e:
                print("[RAG/WARN]", e)

            rag_input = f"[컨텍스트]\n{context}\n\n[사용자 입력]\n{user_text}"

            # 3) 파이프라인 큐
            seg_send, seg_recv = anyio.create_memory_object_stream(3)  # LLM → 세그먼트
            aud_send, aud_recv = anyio.create_memory_object_stream(3)  # 프리페치된 오디오
            all_segments = []

            # 3-1) LLM 세그먼트 생산자(스레드): delta → 문장화 → 세그먼트 큐
            def llm_worker():
                llm_start = time.perf_counter()
                first = True
                try:
                    stream_iter = chat_with_history_stream.stream(
                        {"input": rag_input},
                        config={"configurable": {"session_id": session_id}},
                    )

                    def delta_iter():
                        nonlocal first
                        for piece in stream_iter:
                            if piece and first:
                                first = False
                                print(f"[LLM] first_token_latency_ms={int((time.perf_counter() - llm_start) * 1000)}")
                            yield piece

                    # ★ warm-up 코얼리싱 적용
                    for segment in coalesce_with_warmup(
                        _sentences_from_stream(delta_iter(), flush_chars=10**9),
                        min_first=80,
                        min_next=180
                    ):
                        segment = segment.strip()
                        if not segment:
                            continue
                        all_segments.append(segment)
                        anyio.from_thread.run(seg_send.send, segment)
                finally:
                    anyio.from_thread.run(seg_send.aclose)

            # 3-2) TTS 프리페처(코루틴): 세그먼트 → WAV 바이트
            async def tts_prefetcher():
                async with seg_recv:
                    async for segment in seg_recv:
                        tts_s = time.perf_counter()
                        wav_bytes = await anyio.to_thread.run_sync(tts_render_wav_bytes, segment)
                        tts_e = time.perf_counter()
                        print(f"[TTS/PREFETCH] dur_ms={int((tts_e - tts_s) * 1000)} bytes={len(wav_bytes)} text='{_short(segment)}'")
                        await aud_send.send(wav_bytes)
                await aud_send.aclose()

            # 3-3) 송출기: 첫 청크는 헤더 포함, 이후는 PCM만
            async with aud_recv:
                async with anyio.create_task_group() as tg:
                    tg.start_soon(anyio.to_thread.run_sync, llm_worker)
                    tg.start_soon(tts_prefetcher)

                    first_chunk = True
                    async for wav_chunk in aud_recv:
                        if first_chunk:
                            # WAV 헤더 + PCM 전체 전송 (Unity 쪽이 여기서 포맷 파싱)
                            yield wav_chunk
                            first_chunk = False
                        else:
                            # 이후에는 data 오프셋부터 PCM만 전송 (Unity는 순수 PCM으로 취급)
                            off = _wav_data_offset(wav_chunk)
                            yield wav_chunk[off:]

            # 4) 대화 저장
            final_text = " ".join(all_segments).strip() if all_segments else "[voice-streamed]"
            session_histories[session_id].add_ai_message(final_text)

            t3 = time.perf_counter()
            print(f"[LLM] final_text='{_short(final_text, 200)}' total_segments={len(all_segments)}")
            print(f"[TIME/STREAM] STT={int((t1 - t0) * 1000)}ms TOTAL={int((t3 - t0) * 1000)}ms")

        except Exception as e:
            print("[ERROR]", str(e))
            traceback.print_exc()
            return

    headers = {
        "Cache-Control": "no-store",
        "Content-Disposition": 'inline; filename="speech.wav"',
        "X-Accel-Buffering": "no",
    }
    return StreamingResponse(gen(), media_type="audio/wav", headers=headers)
