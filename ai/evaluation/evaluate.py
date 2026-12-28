"""Measures the real model on invented comments: python evaluation/evaluate.py (needs OLLAMA_URL and AI_API_KEY).

comments.tsv may be looked at while the instructions are written. unseen.tsv may not: it shows whether a change also helps
with comments nobody had in mind."""

import argparse
import pathlib
import sys
import time

import httpx

sys.path.insert(0, str(pathlib.Path(__file__).parent.parent))

from orgyntra_ai.domain.topics import Sentiment, Topic
from orgyntra_ai.llm.ollama import OllamaModel
from orgyntra_ai.services.classifier import CommentClassifier
from orgyntra_ai.services.theme_writer import ThemeWriter
from orgyntra_ai.settings import Settings


def read(name: str) -> list[tuple[str, dict[Topic, Sentiment]]]:
    rows = []
    for line in pathlib.Path(__file__).with_name(name).read_text(encoding="utf-8").splitlines():
        text, _, labels = line.partition("\t")
        pairs = (label.split(":") for label in labels.split(",") if label)
        rows.append((text, {Topic(topic): Sentiment(sentiment) for topic, sentiment in pairs}))
    return rows


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--file", default="comments.tsv", help="which comments to measure")
    parser.add_argument("--every", type=int, default=1, help="measure only every n-th comment")
    parser.add_argument("--themes", type=int, default=3, help="how many themes to write")
    options = parser.parse_args()
    sys.stdout.reconfigure(encoding="utf-8")
    settings = Settings.from_environment()
    client = httpx.Client(base_url=settings.ollama_url, timeout=settings.timeout_seconds)
    model = OllamaModel(client, settings.model, settings.context_size, settings.threads)
    classifier, writer = CommentClassifier(model), ThemeWriter(model)

    rows = read(options.file)
    chosen = rows[:: options.every]
    found = expected = right = right_sentiment = exact = 0
    seconds = []
    for text, labels in chosen:
        started = time.perf_counter()
        answer = {m.topic: m.sentiment for m in classifier.classify(text)}
        seconds.append(time.perf_counter() - started)
        common = labels.keys() & answer.keys()
        found, expected, right = found + len(answer), expected + len(labels), right + len(common)
        right_sentiment += sum(labels[topic] == answer[topic] for topic in common)
        exact += answer == labels
        if answer != labels:
            print(f"- {text}\n    expected {_show(labels)}, got {_show(answer)}")
    print(f"\n{len(chosen)} comments, {sum(seconds) / len(seconds):.1f} s each, longest {max(seconds):.1f} s")
    print(f"completely right: {exact} of {len(chosen)}")
    print(f"topics: precision {right / max(found, 1):.0%}, recall {right / max(expected, 1):.0%}")
    print(f"sentiment where the topic is right: {right_sentiment / max(right, 1):.0%}")

    for topic in list(Topic)[: options.themes]:
        texts = [text for text, labels in rows if labels.get(topic) == Sentiment.NEGATIVE]
        started = time.perf_counter()
        result = writer.write(topic, Sentiment.NEGATIVE, {f"c{i}": text for i, text in enumerate(texts, 1)})
        shown = f"{result.theme.title}: {result.theme.summary}" if result.theme else f"rejected, {result.rejection}"
        print(f"\n{topic} ({time.perf_counter() - started:.1f} s) {shown}")


def _show(labels: dict[Topic, Sentiment]) -> str:
    return ", ".join(f"{topic}:{sentiment}" for topic, sentiment in labels.items()) or "nothing"


if __name__ == "__main__":
    main()
