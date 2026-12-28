using System;
using Orgyntra.Enums.Companies;

namespace Orgyntra.Repositories.CompanyMembers;

/// <summary>A member with the account's name and address, which live on the platform side.</summary>
public sealed record MemberProfile(Guid Id, string? Name, string? Surname, string Email, CompanyRole Role, Guid? DepartmentId);
