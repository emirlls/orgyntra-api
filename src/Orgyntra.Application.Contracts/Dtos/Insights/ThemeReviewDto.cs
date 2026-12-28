using System;
using System.Collections.Generic;
using Orgyntra.Enums.Insights;

namespace Orgyntra.Dtos.Insights;

public class ThemeReviewDto
{
    public string SurveyTitle { get; set; } = default!;

    public AnalysisStatus Analysis { get; set; }

    public DateTime? FinishedAt { get; set; }

    public List<ThemeDto> Themes { get; set; } = [];
}
