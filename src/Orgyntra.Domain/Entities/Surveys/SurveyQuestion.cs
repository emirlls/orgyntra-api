using System;
using System.Collections.Generic;
using System.Linq;
using Orgyntra.Constants;
using Orgyntra.Constants.Surveys;
using Orgyntra.Enums.Surveys;
using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace Orgyntra.Entities.Surveys;

public class SurveyQuestion : Entity<Guid>
{
    public Guid SurveyId { get; private set; }

    public int Order { get; private set; }

    public QuestionKind Kind { get; private set; }

    public SurveyTopic? Topic { get; private set; }

    public string Text { get; private set; } = default!;

    public bool IsRequired { get; private set; }

    public List<SurveyQuestionOption> Options { get; private set; } = [];

    protected SurveyQuestion()
    {
    }

    internal SurveyQuestion(Guid id, Guid surveyId, int order, NewQuestion question, Func<Guid> newId) : base(id)
    {
        var options = question.Options.Select(o => o.Trim()).ToList();
        var hasOptions = question.Kind is QuestionKind.SingleChoice or QuestionKind.MultipleChoice;
        if (hasOptions
                ? options.Count is < SurveyConstants.MinOptions or > SurveyConstants.MaxOptions
                  || options.Any(string.IsNullOrEmpty)
                  || options.Distinct(StringComparer.OrdinalIgnoreCase).Count() != options.Count
                : options.Count > 0)
        {
            throw new BusinessException(ErrorCodes.QuestionOptionsInvalid);
        }

        SurveyId = surveyId;
        Order = order;
        Kind = question.Kind;
        Topic = question.Topic;
        Text = Check.NotNullOrWhiteSpace(question.Text, nameof(question.Text), SurveyConstants.QuestionMaxLength).Trim();
        IsRequired = question.IsRequired;
        Options = options.Select((text, optionOrder) => new SurveyQuestionOption(newId(), id, optionOrder, text)).ToList();
    }
}
