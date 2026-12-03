using HaloPsa.Api.Models.Sites;
using Refit;

namespace HaloPsa.Api.Interfaces;

/// <summary>
/// Interface for Halo Sites API operations
/// </summary>
public interface ISitesApi : IPagedListApi<Site, SiteFilter, SitesResponse>
{
	/// <summary>
	/// Gets a site by ID
	/// </summary>
	Task<Site> GetByIdAsync(int id, CancellationToken cancellationToken);

	/// <summary>
	/// Gets a site by ID, with its details when <paramref name="includeDetails"/> is true
	/// </summary>
	Task<Site> GetByIdAsync(int id, bool includeDetails, CancellationToken cancellationToken);
}

/// <summary>Internal Refit interface for the Sites API</summary>
public interface ISitesRefitApi
{
	/// <summary>Gets sites matching a filter</summary>
	[Get("/api/Site")]
	Task<SitesResponse> GetResponseAsync([Query] SiteFilter? filter, CancellationToken cancellationToken);

	/// <summary>Gets a site by ID</summary>
	[Get("/api/Site/{id}")]
	Task<Site> GetByIdAsync(int id, [Query][AliasAs("includedetails")] bool includeDetails, CancellationToken cancellationToken);
}