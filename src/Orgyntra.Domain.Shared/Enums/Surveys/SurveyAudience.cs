namespace Orgyntra.Enums.Surveys;

public enum SurveyAudience
{
    /// <summary>Every member of the company, those who join later included.</summary>
    Everyone = 1,

    /// <summary>Whoever is in the team at the moment, not only when it was invited.</summary>
    Team = 2,
    Member = 3,

    /// <summary>A member who opened the invite link. Managers see how many there are, never who.</summary>
    Link = 4
}
