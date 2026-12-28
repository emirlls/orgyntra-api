using System;
using Orgyntra.Constants.Surveys;
using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace Orgyntra.Entities.Surveys;

public class SurveyQuestionOption : Entity<Guid>
{
    public Guid QuestionId { get; private set; }

    public int Order { get; private set; }

    public string Text { get; private set; } = default!;

    protected SurveyQuestionOption()
    {
    }

    internal SurveyQuestionOption(Guid id, Guid questionId, int order, string text) : base(id)
    {
        QuestionId = questionId;
        Order = order;
        Text = Check.NotNullOrWhiteSpace(text, nameof(text), SurveyConstants.OptionMaxLength);
    }
}
