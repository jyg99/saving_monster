# app/rag.py
import os
import json
import re
from typing import List

from langchain_openai import OpenAIEmbeddings
from langchain_community.vectorstores import Chroma
from langchain.text_splitter import RecursiveCharacterTextSplitter
from langchain.schema import Document

from app.core.config import settings

# ---- RAG config ----
RAG_MAX_CHARS = 500     # 최종 컨텍스트 하드캡
RAG_K         = 6       # MMR 최종 선택 개수
RAG_FETCH_K   = 20      # MMR 탐색 폭

_SENT_RE   = re.compile(r'(?<=[\.!\?。！？])\s+|\n+')
_BULLET_RE = re.compile(r'^\s*(?:\d+[\.)]|[-•*#]+)\s*')

def debulletize(text: str) -> str:
    text = re.sub(r'\*\*(.*?)\*\*', r'\1', text)
    lines = [_BULLET_RE.sub('', ln).strip() for ln in text.splitlines()]
    s = ' '.join([ln for ln in lines if ln])
    return re.sub(r'\s{2,}', ' ', s).strip()

def sent_split(s: str) -> List[str]:
    return [x.strip() for x in _SENT_RE.split(s) if x and x.strip()]

class RagService:
    def __init__(
        self,
        openai_api_key: str,
        openai_api_base: str | None = None,
        faq_path: str = "data/faqs.json",
        rules_md_path: str = "data/rag_docs.md",
    ):
        self.api_key = openai_api_key
        self.api_base = openai_api_base

        # 1) 문서 로드
        docs: list[Document] = []
        if os.path.exists(faq_path):
            with open(faq_path, "r", encoding="utf-8") as f:
                faqs = json.load(f)
            docs.extend([
                Document(page_content=faq["answer"], metadata={"question": faq["question"], "source": "faq"})
                for faq in faqs
            ])
        if os.path.exists(rules_md_path):
            with open(rules_md_path, "r", encoding="utf-8") as f:
                text = f.read()
            docs.append(Document(page_content=text, metadata={"source": "rules"}))

        if not docs:
            raise RuntimeError("RAG 초기화에 사용할 문서가 없습니다.")

        # 2) 스플릿
        splitter = RecursiveCharacterTextSplitter(
            chunk_size=500, chunk_overlap=50, separators=["\n\n", "\n", ".", " "],
        )
        split_docs = splitter.split_documents(docs)

        # 3) 임베딩 & 벡터DB
        embeddings = OpenAIEmbeddings(
            model="text-embedding-3-large",
            openai_api_key=self.api_key,
            openai_api_base=self.api_base,
        )
        self.vectordb = Chroma.from_documents(split_docs, embeddings)

    def build_context(self, query: str) -> str:
        # 1) MMR로 다양성 확보
        docs = self.vectordb.max_marginal_relevance_search(
            query, k=RAG_K, fetch_k=RAG_FETCH_K, lambda_mult=0.5
        )
        snippets = [getattr(d, "page_content", "").strip()
                    for d in docs if getattr(d, "page_content", None)]
        if not snippets:
            return ""

        joined = debulletize("\n---\n".join(snippets)).strip()
        if len(joined) <= RAG_MAX_CHARS:
            return joined

        # 2) 폴백: 문장 경계에서 하드캡
        out, cur = [], 0
        for s in sent_split(joined):
            if cur + len(s) + 1 > RAG_MAX_CHARS:
                break
            out.append(s)
            cur += len(s) + 1
        return " ".join(out)

# 싱글톤 인스턴스
rag_service = RagService(
    openai_api_key=settings.OPENAI_API_KEY,
    openai_api_base=settings.OPENAI_API_BASE,
)
