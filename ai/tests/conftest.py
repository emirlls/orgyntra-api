import json
from typing import Any

import pytest
from fastapi.testclient import TestClient

from orgyntra_ai.main import create_app
from orgyntra_ai.settings import Settings

KEY = "test-key"


class ScriptedModel:
    """Gives the prepared answers in turn and remembers what it was asked."""

    name = "scripted"

    def __init__(self) -> None:
        self.answers: list[Any] = []
        self.calls: list[tuple[str, str]] = []

    def complete(self, instructions: str, data: str, schema: dict[str, Any], max_tokens: int) -> str:
        self.calls.append((instructions, data))
        answer = self.answers.pop(0)
        if isinstance(answer, Exception):
            raise answer
        return answer if isinstance(answer, str) else json.dumps(answer, ensure_ascii=False)


@pytest.fixture
def model() -> ScriptedModel:
    return ScriptedModel()


@pytest.fixture
def client(model: ScriptedModel) -> TestClient:
    app = create_app(Settings(api_key=KEY, ollama_url="http://unused"), model)
    return TestClient(app, headers={"X-Api-Key": KEY})
