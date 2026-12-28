using System;
using System.ComponentModel.DataAnnotations;
using Orgyntra.Enums.Companies;

namespace Orgyntra.Dtos.Members;

public class MemberUpdateInput
{
    [EnumDataType(typeof(CompanyRole))]
    public CompanyRole Role { get; set; }

    public Guid? DepartmentId { get; set; }
}
