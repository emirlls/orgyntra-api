"""What a theme written by the model must satisfy before a person ever sees it."""

import re
import unicodedata
from collections.abc import Iterable, Mapping
from dataclasses import dataclass
from enum import StrEnum

MIN_SUPPORT = 3
MAX_COPIED_WORDS = 5
TITLE_MAX_LENGTH = 100
SUMMARY_MAX_LENGTH = 500

_WORD = re.compile(r"\w+")
_CONTACT = re.compile(r"@|https?:|www\.", re.IGNORECASE)


@dataclass(frozen=True)
class Theme:
    title: str
    summary: str
    comment_ids: tuple[str, ...]


class Rejection(StrEnum):
    UNREADABLE = "unreadable"
    EMPTY = "empty"
    TOO_LONG = "too_long"
    UNKNOWN_COMMENT = "unknown_comment"
    TOO_FEW_COMMENTS = "too_few_comments"
    NUMBER = "number"
    CONTACT = "contact"
    REDACTION_MARK = "redaction_mark"
    FOREIGN_SCRIPT = "foreign_script"
    COPIED = "copied"


def find_fault(theme: Theme, comments: Mapping[str, str]) -> Rejection | None:
    text = f"{theme.title}\n{theme.summary}"
    if not theme.title.strip() or not theme.summary.strip():
        return Rejection.EMPTY
    if len(theme.title) > TITLE_MAX_LENGTH or len(theme.summary) > SUMMARY_MAX_LENGTH:
        return Rejection.TOO_LONG
    if any(comment_id not in comments for comment_id in theme.comment_ids):
        return Rejection.UNKNOWN_COMMENT
    if len(set(theme.comment_ids)) < MIN_SUPPORT:
        return Rejection.TOO_FEW_COMMENTS
    if any(character.isnumeric() for character in text):
        return Rejection.NUMBER
    if _CONTACT.search(text):
        return Rejection.CONTACT
    if "[" in text or "]" in text:
        return Rejection.REDACTION_MARK
    if any(c.isalpha() and not unicodedata.name(c, "").startswith("LATIN") for c in text):
        return Rejection.FOREIGN_SCRIPT
    if copies(text, comments.values()):
        return Rejection.COPIED
    return None


def copies(text: str, comments: Iterable[str]) -> bool:
    """Whether six words in a row come from one comment: a writer could be recognised by them."""
    runs = _runs(text)
    return any(not runs.isdisjoint(_runs(comment)) for comment in comments)


def _runs(text: str) -> set[tuple[str, ...]]:
    words = _WORD.findall(_fold(text))
    size = MAX_COPIED_WORDS + 1
    return {tuple(words[start : start + size]) for start in range(len(words) - size + 1)}


def _fold(text: str) -> str:
    """One form for "Işık", "IŞIK" and "isik", so that a change of case or accents hides no copy."""
    decomposed = unicodedata.normalize("NFD", text.replace("ı", "i"))
    return "".join(c for c in decomposed if not unicodedata.combining(c)).lower()
