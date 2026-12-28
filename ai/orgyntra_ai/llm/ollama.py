from typing import Any

import httpx

from orgyntra_ai.llm.model import ModelUnavailableError


class OllamaModel:
    """The Ollama server is shared: the context size and the number of threads must be those its other user has, or
    each switch loads the model again. For the same reason nothing is said about how long it stays loaded."""

    def __init__(self, client: httpx.Client, name: str, context_size: int, threads: int | None = None) -> None:
        self._client = client
        self._name = name
        self._options = {"num_ctx": context_size} | ({"num_thread": threads} if threads else {})

    @property
    def name(self) -> str:
        return self._name

    def complete(self, instructions: str, data: str, schema: dict[str, Any], max_tokens: int) -> str:
        try:
            response = self._client.post(
                "/api/chat",
                json={
                    "model": self._name,
                    "stream": False,
                    "format": schema,
                    "options": {"temperature": 0, "seed": 1, "num_predict": max_tokens} | self._options,
                    "messages": [{"role": "system", "content": instructions}, {"role": "user", "content": data}],
                },
            )
            response.raise_for_status()
            content = response.json()["message"]["content"]
        except (httpx.HTTPError, ValueError, KeyError, TypeError) as error:
            # Without the cause: its text may repeat what was sent.
            raise ModelUnavailableError(type(error).__name__) from None
        if not isinstance(content, str):
            raise ModelUnavailableError("content")
        return content
