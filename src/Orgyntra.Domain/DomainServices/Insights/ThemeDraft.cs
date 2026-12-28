using System.Collections.Generic;

namespace Orgyntra.DomainServices.Insights;

/// <param name="Evidence">Places, in the list that was given, of the comments it rests on.</param>
public sealed record ThemeDraft(string Title, string Summary, IReadOnlyCollection<int> Evidence);
