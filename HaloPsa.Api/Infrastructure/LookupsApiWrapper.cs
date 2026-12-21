using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.Lookups;

namespace HaloPsa.Api.Infrastructure;

/// <summary>
/// The Lookups API, which reads the values of a Halo lookup. Read-only.
/// </summary>
/// <remarks>
/// <c>GET /api/Lookup</c> is not paged: one request returns every value of the lookup, as a plain array. A response that
/// is not an array is not read as a partial list; it throws.
/// </remarks>
/// <param name="lookupsRefitApi">The underlying Refit client</param>
public class LookupsApiWrapper(ILookupsRefitApi lookupsRefitApi) : ILookupsApi
{
	/// <inheritdoc />
	public Task<IReadOnlyList<LookupValue>> GetValuesAsync(int lookupId, CancellationToken cancellationToken)
		=> lookupsRefitApi.GetValuesAsync(lookupId, cancellationToken);
}
