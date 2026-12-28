using System.ComponentModel.DataAnnotations;
using Orgyntra.Constants.Insights;

namespace Orgyntra.Dtos.Insights;

public class ThemeTextInput
{
    [Required]
    [StringLength(InsightConstants.ThemeTitleMaxLength)]
    public string Title { get; set; } = default!;

    [Required]
    [StringLength(InsightConstants.ThemeSummaryMaxLength)]
    public string Summary { get; set; } = default!;
}
