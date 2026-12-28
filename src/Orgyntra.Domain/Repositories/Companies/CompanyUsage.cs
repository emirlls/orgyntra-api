namespace Orgyntra.Repositories.Companies;

/// <param name="Members">Active members.</param>
/// <param name="Surveys">Published surveys, closed ones included.</param>
/// <param name="Responses">Of closed surveys only: the count of an open one would show when somebody answers.</param>
public record CompanyUsage(int Members, int Surveys, int Responses);
