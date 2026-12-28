using System;
using System.Collections.Generic;

namespace Orgyntra.Repositories.CompanyMembers;

public sealed record MemberFilter(
    string? Text, Guid? DepartmentId, Guid? TeamId, IReadOnlyCollection<Guid>? MemberIds = null);
