using Orgyntra.Enums.Insights;
using Orgyntra.Enums.Surveys;

namespace Orgyntra.DomainServices.Insights;

public sealed record TopicMention(SurveyTopic Topic, Sentiment Sentiment);
