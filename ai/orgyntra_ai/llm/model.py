from typing import Any, Protocol


class ModelUnavailableError(Exception):
    """The model did not answer; the same request may work later."""


class LanguageModel(Protocol):
    @property
    def name(self) -> str: ...

    def complete(self, instructions: str, data: str, schema: dict[str, Any], max_tokens: int) -> str:
        """Returns JSON that should follow the schema. A cut-off answer may be broken."""
        ...
