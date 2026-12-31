#!/usr/bin/env python3
"""Standalone AI agent for RunUO.T2A.

The agent exposes an OpenAI-compatible /v1/chat/completions endpoint that the
in-game AI assistant (Scripts/Custom/AiAssistant) can call, and uses tools to
search the server documentation/configs/sources before answering. It only uses
the Python standard library.
"""

import argparse
import json
import logging
import math
import os
import re
import ssl
import sys
import threading
import time
import urllib.error
import urllib.request
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from typing import Any, Dict, Iterable, List, Optional, Tuple

LOG = logging.getLogger("runuo.ai_agent")

DEFAULT_SYSTEM_PROMPT = (
    "Ты — отдельный ИИ-агент-помощник игрового сервера Ultima Online RunUO.T2A. "
    "Отвечай по-русски, кратко и по делу (обычно 3–7 предложений). "
    "Перед ответом проверяй факты инструментами search_knowledge и read_file, "
    "если вопрос касается механики, команд, конфигурации или контента шарда. "
    "Не выдумывай правила и не раскрывай ключи/секреты. "
    "Учитывай контекст игрока, переданный в system-сообщении (имя, мир, координаты, "
    "сезон, активные корабли и сложенные корабли в рюкзаке/банке)."
)

TOOL_DEFINITIONS = [
    {
        "type": "function",
        "function": {
            "name": "search_knowledge",
            "description": (
                "Поиск по README, CHANGELOG, конфигам и исходникам помощника. "
                "Возвращает наиболее подходящие фрагменты с путями и номерами строк."
            ),
            "parameters": {
                "type": "object",
                "properties": {
                    "query": {"type": "string", "description": "Поисковый запрос"},
                    "max_results": {
                        "type": "integer",
                        "description": "Сколько фрагментов вернуть (1-8)",
                    },
                },
                "required": ["query"],
            },
        },
    },
    {
        "type": "function",
        "function": {
            "name": "read_file",
            "description": (
                "Прочитать фрагмент текстового файла репозитория (README, конфиг, "
                "исходник). Путь относительно корня сервера."
            ),
            "parameters": {
                "type": "object",
                "properties": {
                    "path": {"type": "string", "description": "Путь файла от корня сервера"},
                    "start_line": {"type": "integer", "description": "Начальная строка (с 1)"},
                    "end_line": {"type": "integer", "description": "Конечная строка (включительно)"},
                },
                "required": ["path"],
            },
        },
    },
]

ALLOWED_READ_SUFFIXES = {
    ".md",
    ".txt",
    ".cfg",
    ".cs",
    ".xml",
    ".json",
    ".yml",
    ".yaml",
    ".py",
    ".sh",
    ".service",
    ".example",
    ".map",
}

BLOCKED_PATH_PARTS = {
    ".git",
    "saves",
    "backups",
    "logs",
    "export",
    "node_modules",
    "__pycache__",
    "obj",
    "bin",
}

BLOCKED_FILES = {
    "config/aiagent.cfg",
    "config/aiassistant.cfg",
    "config/datapath.cfg",
}

SECRET_LINE_RE = re.compile(
    r"(?i)(api[_-]?key|password|passwd|secret|token|authorization)\s*[:=]"
)

STOPWORDS = {
    "и", "в", "во", "на", "с", "со", "по", "у", "о", "об", "от", "до", "за",
    "для", "при", "про", "из", "к", "ко", "не", "ни", "а", "но", "или", "что",
    "как", "где", "когда", "почему", "зачем", "это", "этот", "эта", "эти", "тот",
    "мне", "меня", "мой", "моя", "мои", "мое", "моё", "у", "ли", "же", "бы",
    "можно", "нужно", "есть", "был", "была", "было", "были", "чтобы", "если",
    "подскажи", "скажи", "объясни", "помоги", "пожалуйста",
    "the", "a", "an", "and", "or", "of", "to", "in", "on", "for", "at", "by",
    "is", "are", "was", "were", "be", "do", "does", "did", "can", "could",
    "how", "what", "why", "where", "when", "my", "me", "i", "you", "please",
}


def _parse_bool(value: str, default: bool = False) -> bool:
    if value is None:
        return default
    v = value.strip().lower()
    if v in ("1", "true", "yes", "on"):
        return True
    if v in ("0", "false", "no", "off"):
        return False
    return default


def _parse_int(value: Any, default: int) -> int:
    try:
        return int(value)
    except (TypeError, ValueError):
        return default


def _parse_float(value: Any, default: float) -> float:
    try:
        return float(value)
    except (TypeError, ValueError):
        return default


class AgentConfig:
    """Reads Config/AiAgent.cfg (key=value) with optional environment overrides."""

    DEFAULTS = {
        "AiAgent.Host": "127.0.0.1",
        "AiAgent.Port": "8765",
        "AiAgent.UpstreamUrl": "https://api.openai.com/v1/chat/completions",
        "AiAgent.UpstreamApiKey": "",
        "AiAgent.Model": "gpt-4o-mini",
        "AiAgent.TimeoutSeconds": "45",
        "AiAgent.MaxTokens": "700",
        "AiAgent.Temperature": "0.3",
        "AiAgent.MaxToolRounds": "4",
        "AiAgent.MaxRequestBytes": "262144",
        "AiAgent.AuthToken": "",
        "AiAgent.KnowledgePaths": "README.md,CHANGELOG.md,Config,Scripts/Custom/AiAssistant",
        "AiAgent.SystemPrompt": "",
    }

    ENV_OVERRIDES = {
        "AiAgent.Host": "AI_AGENT_HOST",
        "AiAgent.Port": "AI_AGENT_PORT",
        "AiAgent.UpstreamUrl": "AI_AGENT_UPSTREAM_URL",
        "AiAgent.UpstreamApiKey": "AI_AGENT_UPSTREAM_API_KEY",
        "AiAgent.Model": "AI_AGENT_MODEL",
        "AiAgent.TimeoutSeconds": "AI_AGENT_TIMEOUT_SECONDS",
        "AiAgent.MaxTokens": "AI_AGENT_MAX_TOKENS",
        "AiAgent.Temperature": "AI_AGENT_TEMPERATURE",
        "AiAgent.MaxToolRounds": "AI_AGENT_MAX_TOOL_ROUNDS",
        "AiAgent.AuthToken": "AI_AGENT_AUTH_TOKEN",
        "AiAgent.KnowledgePaths": "AI_AGENT_KNOWLEDGE_PATHS",
        "AiAgent.SystemPrompt": "AI_AGENT_SYSTEM_PROMPT",
    }

    def __init__(self, root: Path, config_path: Path):
        self.root = root
        self.config_path = config_path
        self.values: Dict[str, str] = dict(self.DEFAULTS)
        self._load()

    def _load(self) -> None:
        if not self.config_path.exists():
            LOG.warning("Конфиг %s не найден, используются значения по умолчанию", self.config_path)
            return

        try:
            with self.config_path.open("r", encoding="utf-8") as fh:
                for raw_line in fh:
                    line = raw_line.strip()
                    if not line or line.startswith("#") or "=" not in line:
                        continue
                    key, value = line.split("=", 1)
                    key = key.strip()
                    value = value.strip()
                    if "#" in value:
                        value = value.split("#", 1)[0].strip()
                    self.values[key] = value
        except OSError as exc:
            LOG.warning("Не удалось прочитать %s: %s", self.config_path, exc)

        for key, env_name in self.ENV_OVERRIDES.items():
            if env_name in os.environ and os.environ[env_name] != "":
                self.values[key] = os.environ[env_name]

        # Convenient standard fallback if no dedicated key was specified.
        if not self.values.get("AiAgent.UpstreamApiKey", "").strip():
            fallback_key = os.environ.get("OPENAI_API_KEY", "")
            if fallback_key:
                self.values["AiAgent.UpstreamApiKey"] = fallback_key

    def get_str(self, key: str, default: str = "") -> str:
        value = self.values.get(key, default)
        return value if value is not None else default

    def get_int(self, key: str, default: int) -> int:
        return _parse_int(self.values.get(key), default)

    def get_float(self, key: str, default: float) -> float:
        return _parse_float(self.values.get(key), default)

    @property
    def host(self) -> str:
        return self.get_str("AiAgent.Host", "127.0.0.1")

    @property
    def port(self) -> int:
        return max(1, min(65535, self.get_int("AiAgent.Port", 8765)))

    @property
    def upstream_url(self) -> str:
        return self.get_str("AiAgent.UpstreamUrl", self.DEFAULTS["AiAgent.UpstreamUrl"]).strip()

    @property
    def upstream_api_key(self) -> str:
        return self.get_str("AiAgent.UpstreamApiKey", "").strip()

    @property
    def model(self) -> str:
        return self.get_str("AiAgent.Model", "gpt-4o-mini").strip() or "gpt-4o-mini"

    @property
    def timeout_seconds(self) -> int:
        return max(3, min(300, self.get_int("AiAgent.TimeoutSeconds", 45)))

    @property
    def max_tokens(self) -> int:
        return max(32, min(4000, self.get_int("AiAgent.MaxTokens", 700)))

    @property
    def temperature(self) -> float:
        value = self.get_float("AiAgent.Temperature", 0.3)
        if not math.isfinite(value) or value < 0.0 or value > 2.0:
            return 0.3
        return value

    @property
    def max_tool_rounds(self) -> int:
        return max(0, min(12, self.get_int("AiAgent.MaxToolRounds", 4)))

    @property
    def max_request_bytes(self) -> int:
        return max(4096, min(4 * 1024 * 1024, self.get_int("AiAgent.MaxRequestBytes", 262144)))

    @property
    def auth_token(self) -> str:
        return self.get_str("AiAgent.AuthToken", "").strip()

    @property
    def knowledge_paths(self) -> List[str]:
        raw = self.get_str("AiAgent.KnowledgePaths", self.DEFAULTS["AiAgent.KnowledgePaths"])
        return [item.strip() for item in raw.split(",") if item.strip()]

    @property
    def system_prompt(self) -> str:
        value = self.get_str("AiAgent.SystemPrompt", "").strip()
        return value or DEFAULT_SYSTEM_PROMPT

    @property
    def has_llm(self) -> bool:
        url = self.upstream_url.lower()
        if not url:
            return False
        if self.upstream_api_key:
            return True
        return (
            "localhost" in url
            or "127.0.0.1" in url
            or "[::1]" in url
        )


def _tokenize(text: str) -> List[str]:
    return re.findall(r"[0-9a-zA-Zа-яА-ЯёЁ_]+", (text or "").lower())


def _stem_token(token: str) -> str:
    if len(token) >= 5:
        return token[:4]
    if len(token) >= 4:
        return token[:3]
    return token


class KnowledgeChunk:
    __slots__ = ("path", "start_line", "end_line", "text", "lower", "terms")

    def __init__(self, path: str, start_line: int, end_line: int, text: str):
        self.path = path
        self.start_line = start_line
        self.end_line = end_line
        self.text = text
        self.lower = text.lower()
        self.terms = set(_stem_token(t) for t in _tokenize(text))


class KnowledgeIndex:
    def __init__(self, root: Path, paths: List[str]):
        self.root = root
        self.chunks: List[KnowledgeChunk] = []
        self.indexed_files: List[str] = []
        for rel in paths:
            target = (root / rel).resolve()
            try:
                target.relative_to(root)
            except ValueError:
                LOG.warning("Пропуск пути вне корня сервера: %s", rel)
                continue
            if target.is_file():
                self._index_file(target)
            elif target.is_dir():
                for path in sorted(target.rglob("*")):
                    if path.is_file():
                        self._index_file(path)
        LOG.info(
            "Индекс знаний: %d файлов, %d фрагментов",
            len(self.indexed_files),
            len(self.chunks),
        )

    def _is_safe_index_file(self, path: Path) -> bool:
        try:
            rel = path.resolve().relative_to(self.root)
        except ValueError:
            return False
        lower_parts = [p.lower() for p in rel.parts]
        if any(part in BLOCKED_PATH_PARTS for part in lower_parts):
            return False
        rel_posix = rel.as_posix().lower()
        if rel_posix in BLOCKED_FILES:
            return False
        if path.name.lower().endswith((".bak", ".dll", ".exe", ".pdb", ".bin")):
            return False
        if path.suffix.lower() not in ALLOWED_READ_SUFFIXES:
            return False
        try:
            if path.stat().st_size > 1024 * 1024:
                return False
        except OSError:
            return False
        return True

    def _index_file(self, path: Path) -> None:
        if not self._is_safe_index_file(path):
            return
        try:
            text = path.read_text(encoding="utf-8", errors="replace")
        except OSError:
            return
        rel = path.resolve().relative_to(self.root).as_posix()
        lines = text.splitlines()
        if not lines:
            return
        self.indexed_files.append(rel)

        # Chunk by lines, keeping chunks around 1600 characters.
        start_idx = 0
        current_chars = 0
        current_lines: List[str] = []
        max_chars = 1600
        for line_no, line in enumerate(lines, start=1):
            if current_lines and current_chars + len(line) + 1 > max_chars:
                self.chunks.append(
                    KnowledgeChunk(rel, start_idx + 1, line_no - 1, "\n".join(current_lines))
                )
                overlap = max(0, len(current_lines) - 4)
                current_lines = current_lines[overlap:]
                start_idx = line_no - len(current_lines) - 1
                current_chars = sum(len(x) + 1 for x in current_lines)
            current_lines.append(line)
            current_chars += len(line) + 1
        if current_lines:
            self.chunks.append(
                KnowledgeChunk(rel, start_idx + 1, len(lines), "\n".join(current_lines))
            )

    def search(self, query: str, max_results: int = 4) -> List[Dict[str, Any]]:
        raw_tokens = _tokenize(query)
        tokens = []
        seen = set()
        for token in raw_tokens:
            if len(token) < 2 or token in STOPWORDS:
                continue
            stem = _stem_token(token)
            if stem not in seen:
                seen.add(stem)
                tokens.append(stem)
        if not tokens or not self.chunks:
            return []

        q_lower = (query or "").strip().lower()
        n = len(self.chunks)
        df: Dict[str, int] = {}
        for token in tokens:
            df[token] = sum(1 for chunk in self.chunks if token in chunk.lower)

        scored: List[Tuple[float, KnowledgeChunk]] = []
        for chunk in self.chunks:
            score = 0.0
            if len(q_lower) >= 4 and q_lower in chunk.lower:
                score += 6.0
            for token in tokens:
                occ = chunk.lower.count(token)
                if occ:
                    idf = math.log((n + 1.0) / (df.get(token, 0) + 1.0)) + 1.0
                    score += idf * min(occ, 5)
            if score > 0:
                scored.append((score, chunk))

        scored.sort(key=lambda item: item[0], reverse=True)
        results: List[Dict[str, Any]] = []
        per_file: Dict[str, int] = {}
        for score, chunk in scored:
            if len(results) >= max_results:
                break
            file_count = per_file.get(chunk.path, 0)
            if file_count >= 2:
                continue
            per_file[chunk.path] = file_count + 1
            results.append(
                {
                    "path": chunk.path,
                    "start_line": chunk.start_line,
                    "end_line": chunk.end_line,
                    "score": round(score, 3),
                    "text": chunk.text,
                }
            )
        return results


def _format_search_results(results: List[Dict[str, Any]], max_chars: int = 6000) -> str:
    if not results:
        return "Ничего не найдено."
    parts: List[str] = []
    total = 0
    for item in results:
        header = "=== %s:%d-%d ===" % (
            item["path"],
            item["start_line"],
            item["end_line"],
        )
        block = header + "\n" + item["text"]
        remaining = max_chars - total
        if remaining <= 80:
            break
        if len(block) > remaining:
            block = block[: max(0, remaining - 3)].rstrip() + "..."
        parts.append(block)
        total += len(block) + 2
    return "\n\n".join(parts)


def _redact_line(line: str) -> str:
    if SECRET_LINE_RE.search(line):
        if "=" in line:
            key = line.split("=", 1)[0]
            return key + "=***"
        if ":" in line:
            key = line.split(":", 1)[0]
            return key + ": ***"
        return "***"
    return line


class Agent:
    def __init__(self, cfg: AgentConfig, index: KnowledgeIndex):
        self.cfg = cfg
        self.index = index
        self._ssl_context = ssl.create_default_context()

    def _safe_read_file(self, path_arg: str, start_line: int = 1, end_line: int = 0) -> str:
        if not path_arg or "\x00" in path_arg:
            return "Ошибка: некорректный путь."
        target = (self.cfg.root / path_arg).resolve()
        try:
            rel = target.relative_to(self.cfg.root)
        except ValueError:
            return "Ошибка: путь вне корня сервера запрещён."
        lower_parts = [p.lower() for p in rel.parts]
        if any(part in BLOCKED_PATH_PARTS for part in lower_parts):
            return "Ошибка: этот каталог недоступен для чтения агентом."
        if rel.as_posix().lower() in BLOCKED_FILES:
            return "Ошибка: файл с секретами недоступен для чтения агентом."
        if target.suffix.lower() not in ALLOWED_READ_SUFFIXES:
            return "Ошибка: этот тип файла недоступен для чтения."
        if not target.is_file():
            return "Ошибка: файл не найден."
        try:
            if target.stat().st_size > 1024 * 1024:
                return "Ошибка: файл слишком большой."
            lines = target.read_text(encoding="utf-8", errors="replace").splitlines()
        except OSError as exc:
            return "Ошибка чтения файла: %s" % exc

        total = len(lines)
        start = max(1, _parse_int(start_line, 1))
        end = _parse_int(end_line, 0)
        if end <= 0 or end < start:
            end = min(total, start + 119)
        end = min(total, end, start + 199)
        if start > total:
            return "Файл %s содержит только %d строк." % (rel.as_posix(), total)

        out = []
        for idx in range(start, end + 1):
            out.append("%d: %s" % (idx, _redact_line(lines[idx - 1])))
        return "Файл %s (строки %d-%d из %d):\n%s" % (
            rel.as_posix(),
            start,
            end,
            total,
            "\n".join(out),
        )

    def _execute_tool(self, name: str, arguments: str) -> str:
        try:
            args = json.loads(arguments) if arguments and arguments.strip() else {}
        except json.JSONDecodeError:
            return "Ошибка: аргументы инструмента не являются корректным JSON."
        if not isinstance(args, dict):
            return "Ошибка: аргументы инструмента должны быть объектом JSON."

        if name == "search_knowledge":
            query = str(args.get("query", "")).strip()
            if not query:
                return "Ошибка: пустой поисковый запрос."
            max_results = max(1, min(8, _parse_int(args.get("max_results", 4), 4)))
            results = self.index.search(query, max_results=max_results)
            return _format_search_results(results)
        if name == "read_file":
            return self._safe_read_file(
                str(args.get("path", "")),
                _parse_int(args.get("start_line", 1), 1),
                _parse_int(args.get("end_line", 0), 0),
            )
        return "Ошибка: неизвестный инструмент %s." % name

    def _call_upstream(self, messages: List[Dict[str, Any]], use_tools: bool) -> Dict[str, Any]:
        payload: Dict[str, Any] = {
            "model": self.cfg.model,
            "messages": messages,
            "max_tokens": self.cfg.max_tokens,
            "temperature": self.cfg.temperature,
        }
        if use_tools:
            payload["tools"] = TOOL_DEFINITIONS
            payload["tool_choice"] = "auto"

        data = json.dumps(payload, ensure_ascii=False).encode("utf-8")
        headers = {
            "Content-Type": "application/json; charset=utf-8",
            "Accept": "application/json",
            "User-Agent": "RunUO-T2A-AiAgent/1.0",
        }
        if self.cfg.upstream_api_key:
            headers["Authorization"] = "Bearer " + self.cfg.upstream_api_key

        req = urllib.request.Request(
            self.cfg.upstream_url,
            data=data,
            headers=headers,
            method="POST",
        )
        try:
            with urllib.request.urlopen(
                req, timeout=self.cfg.timeout_seconds, context=self._ssl_context
            ) as resp:
                raw = resp.read()
        except urllib.error.HTTPError as exc:
            body = ""
            try:
                body = exc.read().decode("utf-8", errors="replace")[:500]
            except Exception:
                pass
            raise RuntimeError("Upstream HTTP %d: %s" % (exc.code, body))
        except urllib.error.URLError as exc:
            raise RuntimeError("Upstream недоступен: %s" % exc.reason)
        except TimeoutError:
            raise RuntimeError("Upstream не ответил вовремя.")

        try:
            parsed = json.loads(raw.decode("utf-8", errors="replace"))
        except json.JSONDecodeError as exc:
            raise RuntimeError("Upstream вернул не JSON: %s" % exc)
        if not isinstance(parsed, dict):
            raise RuntimeError("Upstream вернул неожиданный JSON.")
        return parsed

    def _local_answer(self, question: str) -> str:
        q = (question or "").lower()
        parts: List[str] = []
        if any(word in q for word in ("корабл", "лодк", "яхт", "boat", "ship", "якор", "anchor")):
            parts.append(
                "Корабль в Felucca живёт 9 реальных дней даже на якоре. "
                "Сохранить его можно через dry dock: опустить якорь, освободить палубу и трюм, "
                "иметь ключ в рюкзаке и дважды кликнуть по тиллермену снаружи корабля — "
                "корабль станет deed в рюкзаке."
            )
        results = self.index.search(question, max_results=3)
        if results:
            parts.append(
                "Найденные материалы сервера:\n" + _format_search_results(results, max_chars=900)
            )
        if not parts:
            parts.append(
                "LLM не настроен (AiAgent.UpstreamApiKey пуст), и в документации ничего не найдено. "
                "Укажите ключ и модель в Config/AiAgent.cfg."
            )
        else:
            parts.append(
                "(Ответ локального агента без LLM; для полноценного ИИ укажите AiAgent.UpstreamApiKey в Config/AiAgent.cfg.)"
            )
        return "\n\n".join(parts)

    @staticmethod
    def _extract_question(messages: List[Dict[str, Any]]) -> str:
        for message in reversed(messages):
            if message.get("role") == "user":
                content = message.get("content", "")
                if isinstance(content, str):
                    return content
        return ""

    def answer(self, messages: List[Dict[str, Any]]) -> str:
        if not messages:
            raise ValueError("messages не должен быть пустым.")

        # Sanitize and cap incoming history.
        clean_messages: List[Dict[str, Any]] = []
        for raw in messages[-30:]:
            if not isinstance(raw, dict):
                continue
            role = raw.get("role")
            content = raw.get("content", "")
            if role not in ("system", "user", "assistant"):
                continue
            if not isinstance(content, str):
                content = json.dumps(content, ensure_ascii=False)
            clean_messages.append({"role": role, "content": content[:20000]})

        question = self._extract_question(clean_messages)

        if not self.cfg.has_llm:
            return self._local_answer(question)

        work_messages: List[Dict[str, Any]] = [
            {"role": "system", "content": self.cfg.system_prompt}
        ]
        work_messages.extend(clean_messages)

        max_rounds = self.cfg.max_tool_rounds
        for round_idx in range(max_rounds + 1):
            use_tools = round_idx < max_rounds
            try:
                response = self._call_upstream(work_messages, use_tools=use_tools)
            except RuntimeError as exc:
                if use_tools:
                    LOG.warning("Повтор запроса без tools после ошибки: %s", exc)
                    # Some OpenAI-compatible servers do not support tools; retry once
                    # with the top search snippets injected into the prompt.
                    results = self.index.search(question, max_results=5)
                    fallback_messages = [
                        {"role": "system", "content": self.cfg.system_prompt},
                        {
                            "role": "system",
                            "content": "Материалы сервера:\n"
                            + _format_search_results(results, max_chars=5000),
                        },
                    ]
                    fallback_messages.extend(clean_messages)
                    response = self._call_upstream(fallback_messages, use_tools=False)
                    return self._extract_content(response)
                raise

            try:
                choice = response["choices"][0]
                message = choice.get("message") or {}
            except (KeyError, IndexError, TypeError):
                raise RuntimeError("Upstream вернул ответ без choices/message.")

            content = message.get("content") or ""
            tool_calls = message.get("tool_calls") or []
            if not tool_calls:
                content = content.strip() if isinstance(content, str) else str(content)
                if not content:
                    raise RuntimeError("Upstream вернул пустой ответ.")
                return content

            if not use_tools:
                if content.strip():
                    return content.strip()
                raise RuntimeError("Агент не смог завершить цепочку инструментов.")

            # Echo the assistant message with tool_calls, then execute each tool.
            assistant_message: Dict[str, Any] = {
                "role": "assistant",
                "content": content if isinstance(content, str) else "",
                "tool_calls": tool_calls,
            }
            work_messages.append(assistant_message)

            for call in tool_calls:
                call_id = str(call.get("id", ""))
                fn = call.get("function") or {}
                name = str(fn.get("name", ""))
                arguments = fn.get("arguments", "")
                if not isinstance(arguments, str):
                    arguments = json.dumps(arguments, ensure_ascii=False)
                LOG.info("Инструмент %s(%s)", name, arguments[:200])
                result = self._execute_tool(name, arguments)
                work_messages.append(
                    {
                        "role": "tool",
                        "tool_call_id": call_id,
                        "name": name,
                        "content": result,
                    }
                )

        raise RuntimeError("Превышено число раундов вызова инструментов.")

    @staticmethod
    def _extract_content(response: Dict[str, Any]) -> str:
        try:
            choice = response["choices"][0]
            message = choice.get("message") or {}
        except (KeyError, IndexError, TypeError):
            raise RuntimeError("Upstream вернул ответ без choices/message.")
        content = message.get("content") or ""
        if not isinstance(content, str):
            content = str(content)
        content = content.strip()
        if not content:
            raise RuntimeError("Upstream вернул пустой ответ.")
        return content


class AgentHTTPServer(ThreadingHTTPServer):
    daemon_threads = True
    allow_reuse_address = True

    def __init__(self, server_address: Tuple[str, int], agent: Agent):
        super().__init__(server_address, AgentRequestHandler)
        self.agent = agent


class AgentRequestHandler(BaseHTTPRequestHandler):
    server_version = "RunUO-T2A-AiAgent/1.0"

    def log_message(self, format: str, *args: Any) -> None:
        LOG.info("%s - %s", self.address_string(), format % args)

    @property
    def agent(self) -> Agent:
        return self.server.agent  # type: ignore[attr-defined]

    def _send_json(self, status: int, payload: Dict[str, Any]) -> None:
        data = json.dumps(payload, ensure_ascii=False).encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def _check_auth(self) -> bool:
        expected = self.agent.cfg.auth_token
        if not expected:
            return True
        header = self.headers.get("Authorization", "")
        if header != "Bearer " + expected:
            self._send_json(401, {"error": {"message": "Unauthorized"}})
            return False
        return True

    def _read_json_body(self) -> Optional[Dict[str, Any]]:
        try:
            length = int(self.headers.get("Content-Length", "0"))
        except ValueError:
            self._send_json(400, {"error": {"message": "Invalid Content-Length"}})
            return None
        if length <= 0:
            self._send_json(400, {"error": {"message": "Empty request body"}})
            return None
        if length > self.agent.cfg.max_request_bytes:
            self._send_json(413, {"error": {"message": "Request body too large"}})
            return None
        try:
            raw = self.rfile.read(length)
            body = json.loads(raw.decode("utf-8"))
        except (UnicodeDecodeError, json.JSONDecodeError):
            self._send_json(400, {"error": {"message": "Invalid JSON"}})
            return None
        if not isinstance(body, dict):
            self._send_json(400, {"error": {"message": "JSON body must be an object"}})
            return None
        return body

    def do_GET(self) -> None:  # noqa: N802
        if self.path.split("?", 1)[0] == "/health":
            self._send_json(
                200,
                {
                    "status": "ok",
                    "llm_configured": self.agent.cfg.has_llm,
                    "model": self.agent.cfg.model,
                    "knowledge_files": len(self.agent.index.indexed_files),
                    "knowledge_chunks": len(self.agent.index.chunks),
                },
            )
            return
        self._send_json(404, {"error": {"message": "Not found"}})

    def do_POST(self) -> None:  # noqa: N802
        path = self.path.split("?", 1)[0]
        if path not in ("/v1/chat/completions", "/ask"):
            self._send_json(404, {"error": {"message": "Not found"}})
            return
        if not self._check_auth():
            return
        body = self._read_json_body()
        if body is None:
            return

        try:
            if path == "/ask":
                question = str(body.get("question", "")).strip()
                context = str(body.get("context", "")).strip()
                if not question:
                    self._send_json(400, {"error": {"message": "question is required"}})
                    return
                ask_messages: List[Dict[str, Any]] = []
                if context:
                    ask_messages.append({"role": "system", "content": context})
                ask_messages.append({"role": "user", "content": question})
                answer = self.agent.answer(ask_messages)
                self._send_json(200, {"answer": answer})
                return

            raw_messages = body.get("messages")
            if not isinstance(raw_messages, list) or not raw_messages:
                self._send_json(400, {"error": {"message": "messages must be a non-empty list"}})
                return
            chat_messages: List[Dict[str, Any]] = [
                item for item in raw_messages if isinstance(item, dict)
            ]
            if not chat_messages:
                self._send_json(400, {"error": {"message": "messages must contain objects"}})
                return
            answer = self.agent.answer(chat_messages)
            model = self.agent.cfg.model
            self._send_json(
                200,
                {
                    "id": "chatcmpl-agent-%d" % int(time.time() * 1000),
                    "object": "chat.completion",
                    "created": int(time.time()),
                    "model": model,
                    "choices": [
                        {
                            "index": 0,
                            "message": {"role": "assistant", "content": answer},
                            "finish_reason": "stop",
                        }
                    ],
                    "usage": {},
                },
            )
        except ValueError as exc:
            self._send_json(400, {"error": {"message": str(exc)}})
        except Exception as exc:
            LOG.exception("Ошибка обработки запроса")
            self._send_json(502, {"error": {"message": str(exc)}})


def build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(description="RunUO.T2A standalone AI agent")
    parser.add_argument(
        "--root",
        default=os.environ.get("AI_AGENT_ROOT", str(Path(__file__).resolve().parents[2])),
        help="Корень сервера RunUO.T2A (по умолчанию определяется относительно скрипта)",
    )
    parser.add_argument(
        "--config",
        default=os.environ.get("AI_AGENT_CONFIG", ""),
        help="Путь к конфигу (по умолчанию <root>/Config/AiAgent.cfg)",
    )
    parser.add_argument("--host", default="", help="Переопределить адрес прослушивания")
    parser.add_argument("--port", type=int, default=0, help="Переопределить порт")
    parser.add_argument("--check", action="store_true", help="Проверить конфиг и индекс и выйти")
    parser.add_argument("--ask", default=None, help="Задать один вопрос без запуска HTTP-сервера")
    parser.add_argument("--ask-context", default="", help="Контекст для --ask")
    parser.add_argument("--log-level", default="INFO", help="Уровень логирования")
    return parser


def main(argv: Optional[List[str]] = None) -> int:
    args = build_parser().parse_args(argv)
    logging.basicConfig(
        level=getattr(logging, str(args.log_level).upper(), logging.INFO),
        format="%(asctime)s %(levelname)s %(name)s: %(message)s",
    )

    root = Path(args.root).resolve()
    config_path = Path(args.config).resolve() if args.config else root / "Config" / "AiAgent.cfg"
    cfg = AgentConfig(root, config_path)
    index = KnowledgeIndex(root, cfg.knowledge_paths)
    agent = Agent(cfg, index)

    if args.check:
        print("root:", root)
        print("config:", config_path)
        print("llm_configured:", cfg.has_llm)
        print("upstream_url:", cfg.upstream_url)
        print("model:", cfg.model)
        print("knowledge_files:", len(index.indexed_files))
        print("knowledge_chunks:", len(index.chunks))
        return 0

    if args.ask is not None:
        messages = []
        if args.ask_context:
            messages.append({"role": "system", "content": args.ask_context})
        messages.append({"role": "user", "content": args.ask})
        try:
            print(agent.answer(messages))
            return 0
        except Exception as exc:
            print("Ошибка: %s" % exc, file=sys.stderr)
            return 1

    host = args.host or cfg.host
    port = args.port or cfg.port
    server = AgentHTTPServer((host, port), agent)
    LOG.info(
        "AI agent запущен на http://%s:%d (LLM: %s, модель: %s, фрагментов: %d)",
        host,
        port,
        "да" if cfg.has_llm else "нет (локальный поиск)",
        cfg.model,
        len(index.chunks),
    )
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        LOG.info("Остановка AI agent")
    finally:
        server.server_close()
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
