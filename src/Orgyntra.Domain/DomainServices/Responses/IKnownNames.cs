using System.Collections.Generic;
using System.Threading.Tasks;

namespace Orgyntra.DomainServices.Responses;

/// <summary>The words that names in the current company are made of, without saying whose they are.</summary>
public interface IKnownNames
{
    Task<IReadOnlyCollection<string>> GetAsync();
}
