using System;
using System.Collections.Generic;
using System.Linq;
using Shouldly;
using Xunit;

namespace Orgyntra.DomainServices.Responses;

public class DepartmentGroupsTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid();

    private static HashSet<Guid> Find(params (Guid Id, int Count)[] counts) => DepartmentGroups.FindSeparate(counts.ToDictionary(x => x.Id, x => x.Count));

    [Fact]
    public void Large_departments_stand_on_their_own() => Find((A, 5), (B, 9)).ShouldBe([A, B], ignoreOrder: true);

    [Fact]
    public void Small_ones_are_counted_together() => Find((A, 8), (B, 4), (C, 3)).ShouldBe([A]);

    [Fact]
    public void What_is_left_over_takes_in_the_smallest_department_when_it_is_small_itself()
        => Find((A, 5), (B, 9), (C, 1)).ShouldBe([B]);

    [Fact]
    public void People_without_a_department_are_not_exposed_either() => Find((A, 7), (B, 6), (Guid.Empty, 2)).ShouldBe([A]);

    [Fact]
    public void One_group_alone_is_no_breakdown()
    {
        Find((A, 12)).ShouldBeEmpty();
        Find((A, 6), (B, 1)).ShouldBeEmpty();
        Find((A, 2), (B, 1)).ShouldBeEmpty();
        Find().ShouldBeEmpty();
    }
}
