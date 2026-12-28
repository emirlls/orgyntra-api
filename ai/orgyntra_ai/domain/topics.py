from enum import StrEnum


class Topic(StrEnum):
    """The same names as the topics of survey questions."""

    DIRECTION = "Direction"
    MANAGEMENT = "Management"
    CULTURE = "Culture"
    COMPENSATION = "Compensation"
    WORK_LIFE_BALANCE = "WorkLifeBalance"
    CAREER = "Career"
    JOB_SECURITY = "JobSecurity"
    WORKLOAD = "Workload"
    TEAMWORK = "Teamwork"
    ENGAGEMENT = "Engagement"
    TOOLS = "Tools"


class Sentiment(StrEnum):
    NEGATIVE = "Negative"
    NEUTRAL = "Neutral"
    POSITIVE = "Positive"


TOPIC_NAMES: dict[Topic, str] = {
    Topic.DIRECTION: "şirketin yönü, hedefleri ve stratejisi",
    Topic.MANAGEMENT: "yöneticiler, yönetim iletişimi ve şeffaflık",
    Topic.CULTURE: "çalışma ortamı, saygı, güven ve adalet",
    Topic.COMPENSATION: "maaş, prim, yan haklar",
    Topic.WORK_LIFE_BALANCE: "mesai, izin, uzaktan çalışma, özel hayata zaman",
    Topic.CAREER: "terfi, eğitim, gelişim fırsatları",
    Topic.JOB_SECURITY: "iş güvencesi, işten çıkarılma kaygısı",
    Topic.WORKLOAD: "iş miktarı, yetersiz kişi veya kaynak, teslim baskısı",
    Topic.TEAMWORK: "ekip içi ve ekipler arası iş birliği",
    Topic.ENGAGEMENT: "motivasyon, bağlılık, takdir görme",
    Topic.TOOLS: "bilgisayar, yazılım, araçlar ve iş süreçleri",
}

SENTIMENT_NAMES: dict[Sentiment, str] = {
    Sentiment.NEGATIVE: "olumsuz",
    Sentiment.NEUTRAL: "nötr",
    Sentiment.POSITIVE: "olumlu",
}
