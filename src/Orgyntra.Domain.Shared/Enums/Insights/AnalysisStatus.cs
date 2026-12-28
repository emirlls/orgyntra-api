namespace Orgyntra.Enums.Insights;

public enum AnalysisStatus
{
    /// <summary>For the night, or for another attempt after a failure.</summary>
    Waiting = 1,
    Completed = 2,

    /// <summary>After the last attempt; someone has to start it again.</summary>
    Failed = 3
}
