namespace Orgyntra.Enums.Audit;

public enum AuditActor
{
    Person = 1,

    /// <summary>A platform administrator acted on the company.</summary>
    Platform = 2,

    /// <summary>The application acted by itself, for example when a survey's time was over.</summary>
    Automatic = 3
}
