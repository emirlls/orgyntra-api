import secrets
from typing import Annotated

from fastapi import APIRouter, Depends, Header, HTTPException

from orgyntra_ai.api.schemas import (
    AboutResponse,
    ClassificationRequest,
    ClassificationResponse,
    Mention,
    ThemeContent,
    ThemeRequest,
    ThemeResponse,
)
from orgyntra_ai.llm.model import LanguageModel
from orgyntra_ai.services import classifier, theme_writer
from orgyntra_ai.services.classifier import CommentClassifier
from orgyntra_ai.services.theme_writer import ThemeWriter


def create_router(model: LanguageModel, api_key: str) -> APIRouter:
    comments = CommentClassifier(model)
    themes = ThemeWriter(model)

    def check_key(x_api_key: Annotated[str, Header()] = "") -> None:
        if not secrets.compare_digest(x_api_key.encode(), api_key.encode()):
            raise HTTPException(401)

    router = APIRouter(prefix="/v1", dependencies=[Depends(check_key)])

    @router.get("/about")
    def about() -> AboutResponse:
        return AboutResponse(model=model.name, prompt_version=f"{classifier.PROMPT_VERSION}, {theme_writer.PROMPT_VERSION}")

    @router.post("/classifications")
    def classify(request: ClassificationRequest) -> ClassificationResponse:
        return ClassificationResponse(
            topics=[Mention(topic=m.topic, sentiment=m.sentiment) for m in comments.classify(request.text)]
        )

    @router.post("/themes")
    def write_theme(request: ThemeRequest) -> ThemeResponse:
        texts = {comment.id: comment.text for comment in request.comments}
        if len(texts) != len(request.comments):
            raise HTTPException(422, "Two comments have the same id.")
        result = themes.write(request.topic, request.sentiment, texts)
        content = result.theme and ThemeContent(
            title=result.theme.title, summary=result.theme.summary, comment_ids=list(result.theme.comment_ids)
        )
        return ThemeResponse(theme=content, rejection=result.rejection)

    return router
