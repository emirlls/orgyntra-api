using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;

namespace Orgyntra.Surveys;

public class SurveyListItemDto
{
    public Guid Id { get; set; }

    public string Title { get; set; } = default!;

    public SurveyStatus Status { get; set; }

    public DateTime? EndsAt { get; set; }
}

public class SurveyDto : SurveyListItemDto
{
    public string? Description { get; set; }

    public List<QuestionDto> Questions { get; set; } = [];

    /// <summary>Sent back when saving, so two people do not overwrite each other.</summary>
    public string ConcurrencyStamp { get; set; } = default!;
}

public class QuestionDto
{
    public Guid Id { get; set; }

    public QuestionKind Kind { get; set; }

    public SurveyTopic? Topic { get; set; }

    public string Text { get; set; } = default!;

    public bool IsRequired { get; set; }

    public List<OptionDto> Options { get; set; } = [];
}

public class OptionDto
{
    public Guid Id { get; set; }

    public string Text { get; set; } = default!;
}

public class SurveyCreateInput
{
    [Required]
    [StringLength(SurveyConstants.TitleMaxLength)]
    public string Title { get; set; } = default!;

    /// <summary>Starts with the ready-made question set instead of an empty one.</summary>
    public bool UseTemplate { get; set; }
}

public class SurveyUpdateInput
{
    [Required]
    [StringLength(SurveyConstants.TitleMaxLength)]
    public string Title { get; set; } = default!;

    [StringLength(SurveyConstants.DescriptionMaxLength)]
    public string? Description { get; set; }

    public DateTime? EndsAt { get; set; }

    [MaxLength(SurveyConstants.MaxQuestions)]
    public List<QuestionInput> Questions { get; set; } = [];

    [Required]
    public string ConcurrencyStamp { get; set; } = default!;
}

public class QuestionInput
{
    [EnumDataType(typeof(QuestionKind))]
    public QuestionKind Kind { get; set; }

    [EnumDataType(typeof(SurveyTopic))]
    public SurveyTopic? Topic { get; set; }

    [Required]
    [StringLength(SurveyConstants.QuestionMaxLength)]
    public string Text { get; set; } = default!;

    public bool IsRequired { get; set; }

    [MaxLength(SurveyConstants.MaxOptions)]
    public List<string> Options { get; set; } = [];
}

public class SurveyEndInput
{
    public DateTime EndsAt { get; set; }
}

public class SurveyInviteInput
{
    public bool Everyone { get; set; }

    [MaxLength(500)]
    public List<Guid> TeamIds { get; set; } = [];

    [MaxLength(500)]
    public List<Guid> MemberIds { get; set; } = [];
}

public class SurveyInviteesDto
{
    /// <summary>Everyone's invitation, when the whole company is invited.</summary>
    public Guid? EveryoneId { get; set; }

    public List<InvitedTeamDto> Teams { get; set; } = [];

    public List<InvitedMemberDto> Members { get; set; } = [];

    /// <summary>How many opened the link; who they are is not told, because it hints at who answered.</summary>
    public int LinkCount { get; set; }

    public string? InviteCode { get; set; }

    /// <summary>How many answered. Nobody is told who.</summary>
    public int ResponseCount { get; set; }

    /// <summary>People who may answer, each counted once.</summary>
    public int InvitedCount { get; set; }
}

public class InvitedTeamDto : EntityDto<Guid>
{
    public Guid TeamId { get; set; }

    public string Name { get; set; } = default!;
}

public class InvitedMemberDto : EntityDto<Guid>
{
    public Guid MemberId { get; set; }

    public string? Name { get; set; }

    public string? Surname { get; set; }

    public string Email { get; set; } = default!;
}

public class MySurveyDto
{
    public Guid Id { get; set; }

    public string Title { get; set; } = default!;

    public string? Description { get; set; }

    public DateTime EndsAt { get; set; }

    public bool HasAnswered { get; set; }
}

public class MySurveyDetailsDto : MySurveyDto
{
    public List<QuestionDto> Questions { get; set; } = [];

    /// <summary>The member's own, as they were stored; empty before the first time.</summary>
    public List<AnswerDto> Answers { get; set; } = [];
}

public class AnswerDto
{
    public Guid QuestionId { get; set; }

    /// <summary>1 to 5 on a scale; 1 yes, 2 no, 3 not sure.</summary>
    public int? Number { get; set; }

    [MaxLength(SurveyConstants.MaxOptions)]
    public List<Guid> OptionIds { get; set; } = [];

    [StringLength(SurveyConstants.AnswerMaxLength)]
    public string? Text { get; set; }
}

public class AnswersInput
{
    [MaxLength(SurveyConstants.MaxQuestions)]
    public List<AnswerDto> Answers { get; set; } = [];
}

public class SurveyJoinInput
{
    [Required]
    [StringLength(128)]
    public string Code { get; set; } = default!;
}

public class SurveyJoinedDto
{
    public Guid CompanyId { get; set; }
}
