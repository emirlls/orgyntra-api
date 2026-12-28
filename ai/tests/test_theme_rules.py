import pytest

from orgyntra_ai.domain.theme_rules import Rejection, Theme, copies, find_fault

COMMENTS = {
    "c1": "Toplantılar yüzünden asıl işimize bir türlü zaman kalmıyor.",
    "c2": "Her gün üst üste toplantı var, odaklanamıyorum.",
    "c3": "Toplantı sayısı azalmalı.",
}
IDS = ("c1", "c2", "c3")
GOOD = "Çalışanlar toplantı yoğunluğunun odaklanmayı zorlaştırdığını belirtiyor."


def test_a_theme_in_its_own_words_passes():
    assert find_fault(Theme("Toplantı yoğunluğu", GOOD, IDS), COMMENTS) is None


@pytest.mark.parametrize(
    ("title", "summary", "ids", "fault"),
    [
        ("", GOOD, IDS, Rejection.EMPTY),
        ("Toplantı", "a" * 501, IDS, Rejection.TOO_LONG),
        ("Toplantı", GOOD, ("c1", "c2", "c9"), Rejection.UNKNOWN_COMMENT),
        ("Toplantı", GOOD, ("c1", "c2", "c2"), Rejection.TOO_FEW_COMMENTS),
        ("Toplantı", "Çalışanlar günde 3 toplantı yapıyor.", IDS, Rejection.NUMBER),
        ("Toplantı", "Ayrıntı için www.ornek.com adresine bakın.", IDS, Rejection.CONTACT),
        ("Toplantı", "[isim] çok toplantı yapıyor.", IDS, Rejection.REDACTION_MARK),
        ("Toplantı 会议", GOOD, IDS, Rejection.FOREIGN_SCRIPT),
        ("Toplantı", "TOPLANTILAR yüzünden asıl işimize bir türlü, diyorlar.", IDS, Rejection.COPIED),
    ],
)
def test_what_is_thrown_away(title, summary, ids, fault):
    assert find_fault(Theme(title, summary, ids), COMMENTS) == fault


def test_five_words_in_a_row_are_not_a_copy_and_six_are():
    assert not copies("bir iki üç dört beş", ["bir iki üç dört beş altı"])
    assert copies("Bir, iki; üç dört beş ALTI", ["sıfır bir iki üç dört beş altı"])
