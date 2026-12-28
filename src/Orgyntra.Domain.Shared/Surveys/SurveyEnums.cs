namespace Orgyntra.Surveys;

/// <summary>Values are stored; never renumber them.</summary>
public enum SurveyStatus
{
    Draft = 1,
    Published = 2,
    Closed = 3
}

public enum QuestionKind
{
    /// <summary>1 to 5.</summary>
    Scale = 1,

    /// <summary>Yes, no or not sure.</summary>
    YesNo = 2,
    SingleChoice = 3,
    MultipleChoice = 4,
    Text = 5
}

/// <summary>What a question is about; reports average by it.</summary>
public enum SurveyTopic
{
    Direction = 1,
    Management = 2,
    Culture = 3,
    Compensation = 4,
    WorkLifeBalance = 5,
    Career = 6,
    JobSecurity = 7,
    Workload = 8,
    Teamwork = 9,
    Engagement = 10,
    Tools = 11
}
