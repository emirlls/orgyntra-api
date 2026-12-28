"""Sorts written answers by topic and sums them up. Keeps nothing and never logs a text."""

import httpx
from fastapi import FastAPI, Request
from fastapi.exceptions import RequestValidationError
from fastapi.responses import JSONResponse

from orgyntra_ai.api.routes import create_router
from orgyntra_ai.llm.model import LanguageModel, ModelUnavailableError
from orgyntra_ai.llm.ollama import OllamaModel
from orgyntra_ai.settings import Settings


def create_app(settings: Settings | None = None, model: LanguageModel | None = None) -> FastAPI:
    settings = settings or Settings.from_environment()
    model = model or OllamaModel(
        httpx.Client(base_url=settings.ollama_url, timeout=settings.timeout_seconds),
        settings.model,
        settings.context_size,
        settings.threads,
    )
    app = FastAPI(title="Orgyntra AI", docs_url=None, redoc_url=None, openapi_url=None)
    app.include_router(create_router(model, settings.api_key))

    @app.get("/health")
    def health() -> dict[str, str]:
        return {"status": "ok"}

    @app.exception_handler(ModelUnavailableError)
    def model_unavailable(_: Request, __: ModelUnavailableError) -> JSONResponse:
        return JSONResponse({"detail": "The model is not available."}, 503)

    @app.exception_handler(RequestValidationError)
    def invalid(_: Request, error: RequestValidationError) -> JSONResponse:
        # FastAPI's own answer repeats the input, and with it the comments.
        return JSONResponse({"detail": [{"loc": e["loc"], "type": e["type"]} for e in error.errors()]}, 422)

    return app
