using System.Collections.Generic;
using System.Linq;
using Orgyntra.Dtos.Surveys;
using Orgyntra.Entities.Surveys;

namespace Orgyntra.Services.Surveys;

internal static class QuestionDtos
{
    public static List<QuestionDto> From(Survey survey) => survey.Questions.OrderBy(q => q.Order).Select(q => new QuestionDto
    {
        Id = q.Id,
        Kind = q.Kind,
        Topic = q.Topic,
        Text = q.Text,
        IsRequired = q.IsRequired,
        Options = q.Options.OrderBy(o => o.Order).Select(o => new OptionDto { Id = o.Id, Text = o.Text }).ToList()
    }).ToList();
}
