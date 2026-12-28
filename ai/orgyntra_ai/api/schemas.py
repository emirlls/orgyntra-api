from typing import Annotated

from pydantic import BaseModel, ConfigDict, Field
from pydantic.alias_generators import to_camel

from orgyntra_ai.domain.theme_rules import MIN_SUPPORT, Rejection
from orgyntra_ai.domain.topics import Sentiment, Topic

CommentText = Annotated[str, Field(min_length=1, max_length=2000)]


class Message(BaseModel):
    model_config = ConfigDict(alias_generator=to_camel, populate_by_name=True, extra="forbid")


class ClassificationRequest(Message):
    text: CommentText


class Mention(Message):
    topic: Topic
    sentiment: Sentiment


class ClassificationResponse(Message):
    topics: list[Mention]


class Comment(Message):
    id: str = Field(min_length=1, max_length=40)
    text: CommentText


class ThemeRequest(Message):
    topic: Topic
    sentiment: Sentiment
    comments: list[Comment] = Field(min_length=MIN_SUPPORT, max_length=60)


class ThemeContent(Message):
    title: str
    summary: str
    comment_ids: list[str]


class ThemeResponse(Message):
    """Without a theme, the reason why the one written was thrown away."""

    theme: ThemeContent | None
    rejection: Rejection | None


class AboutResponse(Message):
    model: str
    prompt_version: str
