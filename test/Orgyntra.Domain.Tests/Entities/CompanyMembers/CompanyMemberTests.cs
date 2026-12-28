using System;
using Orgyntra.Enums.Companies;
using Shouldly;
using Xunit;

namespace Orgyntra.Entities.CompanyMembers;

public class CompanyMemberTests
{
    [Fact]
    public void A_new_member_is_active_until_deactivated()
    {
        var member = new CompanyMember(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), CompanyRole.Employee);
        member.IsActive.ShouldBeTrue();

        member.Deactivate();
        member.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void A_member_needs_a_company_an_account_and_a_known_role()
    {
        Should.Throw<ArgumentException>(() => new CompanyMember(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), CompanyRole.Employee));
        Should.Throw<ArgumentException>(() => new CompanyMember(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, CompanyRole.Employee));
        Should.Throw<ArgumentException>(() => new CompanyMember(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), (CompanyRole)99));
    }
}
