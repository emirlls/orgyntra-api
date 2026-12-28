using System;
using System.Collections.Generic;
using System.Linq;

namespace Orgyntra.DomainServices.Responses;

/// <summary>Puts small departments together, so a breakdown never shows a handful of people.</summary>
public static class DepartmentGroups
{
    public const int Smallest = 5;

    /// <param name="counts">Responses by department; those without one are under an empty id.</param>
    /// <returns>
    /// The departments that stand on their own. Whatever is left over is never small either: it takes in the smallest
    /// departments until it is large enough, since otherwise it could be found by subtracting the others from the whole.
    /// </returns>
    public static HashSet<Guid> FindSeparate(IReadOnlyDictionary<Guid, int> counts)
    {
        var separate = counts.Where(x => x.Key != Guid.Empty && x.Value >= Smallest).OrderBy(x => x.Value).ThenBy(x => x.Key).ToList();
        var together = counts.Values.Sum() - separate.Sum(x => x.Value);
        while (together is > 0 and < Smallest && separate.Count > 0)
        {
            together += separate[0].Value;
            separate.RemoveAt(0);
        }

        // One group alone is the whole company again.
        return separate.Count + (together > 0 ? 1 : 0) < 2 ? [] : separate.Select(x => x.Key).ToHashSet();
    }
}
