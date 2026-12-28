import os
from collections.abc import Mapping
from dataclasses import dataclass


@dataclass(frozen=True)
class Settings:
    api_key: str
    ollama_url: str
    model: str = "qwen3:4b-instruct-2507-q4_K_M"
    context_size: int = 8192
    threads: int | None = None
    timeout_seconds: float = 300

    @classmethod
    def from_environment(cls, environment: Mapping[str, str] = os.environ) -> "Settings":
        missing = [name for name in ("AI_API_KEY", "OLLAMA_URL") if not environment.get(name)]
        if missing:
            raise RuntimeError(f"{' and '.join(missing)} must be set.")
        return cls(
            api_key=environment["AI_API_KEY"],
            ollama_url=environment["OLLAMA_URL"],
            model=environment.get("OLLAMA_MODEL") or cls.model,
            context_size=int(environment.get("OLLAMA_CONTEXT_SIZE") or cls.context_size),
            threads=int(environment["OLLAMA_NUM_THREAD"]) if environment.get("OLLAMA_NUM_THREAD") else None,
            timeout_seconds=float(environment.get("OLLAMA_TIMEOUT_SECONDS") or cls.timeout_seconds),
        )
