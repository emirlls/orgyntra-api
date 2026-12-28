using System.Collections.Generic;
using Orgyntra.Enums.Surveys;

namespace Orgyntra.Entities.Surveys;

public sealed record NewQuestion(QuestionKind Kind, SurveyTopic? Topic, string Text, bool IsRequired, IReadOnlyList<string> Options);
