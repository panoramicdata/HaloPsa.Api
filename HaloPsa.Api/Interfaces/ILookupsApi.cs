using HaloPsa.Api.Models.Lookups;
using Refit;

namespace HaloPsa.Api.Interfaces;

/// <summary>
/// Interface for reading lookup values. Read-only.
/// </summary>
public interface ILookupsApi
{
	/// <summary>
	/// Gets every value of a lookup
	/// </summary>
	/// <param name="lookupId">The lookup's ID, sent as <c>lookupid</c></param>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>The lookup's values, in Halo's order</returns>
	Task<IReadOnlyList<LookupValue>> GetValuesAsync(int lookupId, CancellationToken cancellationToken);
}

/// <summary>Internal Refit interface for the Lookups API</summary>
public interface ILookupsRefitApi
{
	/// <summary>Gets the values of a lookup</summary>
	[Get("/api/Lookup")]
	Task<IReadOnlyList<LookupValue>> GetValuesAsync([Query][AliasAs("lookupid")] int lookupId, CancellationToken cancellationToken);
}
