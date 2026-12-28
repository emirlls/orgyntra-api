using System;
using System.Collections.Generic;

namespace Orgyntra.Entities.PendingResponses;

/// <param name="Number">1 to 5 on a scale; 1 yes, 2 no, 3 not sure.</param>
public sealed record GivenAnswer(Guid QuestionId, int? Number, IReadOnlyList<Guid> OptionIds, string? Text);
