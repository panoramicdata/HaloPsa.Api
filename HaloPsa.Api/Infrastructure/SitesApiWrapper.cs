using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.Sites;

namespace HaloPsa.Api.Infrastructure;

/// <summary>
/// The Sites API
/// </summary>
/// <param name="sitesRefitApi">The underlying Refit client</param>
/// <param name="paging">The paging limits for <c>GetAllAsync</c></param>
public class SitesApiWrapper(ISitesRefitApi sitesRefitApi, PagingOptions paging)
	: PagedListApi<Site, SiteFilter, SitesResponse>(paging, "site", "sites", site => site.Id), ISitesApi
{
	/// <inheritdoc />
	protected override Task<SitesResponse> SendAsync(SiteFilter? filter, CancellationToken cancellationToken)
		=> sitesRefitApi.GetResponseAsync(filter, cancellationToken);

	/// <inheritdoc />
	public Task<Site> GetByIdAsync(int id, CancellationToken cancellationToken)
		=> GetByIdAsync(id, includeDetails: false, cancellationToken);

	/// <inheritdoc />
	public Task<Site> GetByIdAsync(int id, bool includeDetails, CancellationToken cancellationToken)
		=> sitesRefitApi.GetByIdAsync(id, includeDetails, cancellationToken);
}