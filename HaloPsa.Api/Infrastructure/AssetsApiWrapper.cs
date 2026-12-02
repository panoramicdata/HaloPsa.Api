using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.Assets;

namespace HaloPsa.Api.Infrastructure;

/// <summary>
/// Wrapper for Assets API that provides both raw responses and convenient array access
/// </summary>
public class AssetsApiWrapper(IAssetsRefitApi assetsRefitApi) : IAssetsApi
{
	/// <summary>
	/// Get all assets - Returns unwrapped array for convenience
	/// </summary>
	public async Task<IReadOnlyList<Asset>> GetAllAsync(CancellationToken cancellationToken)
	{
		var response = await GetResponseAsync(cancellationToken);
		return response.Assets;
	}

	/// <summary>
	/// Get all assets - Returns wrapped response
	/// </summary>
	public async Task<AssetsResponse> GetResponseAsync(CancellationToken cancellationToken)
	{
		return await assetsRefitApi.GetResponseAsync(cancellationToken);
	}

	/// <summary>
	/// Get an asset by ID
	/// </summary>
	public async Task<Asset> GetByIdAsync(int id, CancellationToken cancellationToken)
	{
		return await assetsRefitApi.GetByIdAsync(id, cancellationToken);
	}

	/// <summary>
	/// The page size used by <see cref="GetAllPagedAsync"/> when the filter does not set one
	/// </summary>
	public static int DefaultPageSize { get; } = 100;

	/// <summary>
	/// The most pages <see cref="GetAllPagedAsync"/> will request in one pass before giving up
	/// </summary>
	public static int MaxPages { get; } = 1000;

	/// <summary>
	/// How many times <see cref="GetAllPagedAsync"/> starts the listing again because Halo's reported total changed
	/// part-way through, before giving up
	/// </summary>
	public static int MaxAttempts { get; } = 3;

	/// <inheritdoc />
	public Task<AssetsResponse> GetResponseAsync(AssetFilter? filter, CancellationToken cancellationToken)
		=> assetsRefitApi.GetResponseAsync(filter, cancellationToken);

	/// <summary>
	/// Gets every asset matching the filter, for example every asset on a contract, reading page by page until Halo
	/// returns an empty page, and checks the result against the total Halo reports
	/// </summary>
	/// <remarks>
	/// Pagination is always switched on whatever the filter's <see cref="AssetFilter.Paginate"/>,
	/// <see cref="AssetFilter.PageNo"/> and <see cref="AssetFilter.Count"/> say, and <see cref="AssetFilter.PageSize"/>
	/// is used when set and <see cref="DefaultPageSize"/> otherwise. The paging checks are those described on
	/// <see cref="SitesApiWrapper.GetAllPagedAsync"/>.
	/// </remarks>
	/// <param name="filter">Filter options, or <see langword="null"/> for every asset</param>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>Every matching asset</returns>
	/// <exception cref="InvalidOperationException">Halo is ignoring <c>page_no</c>; the collected assets did not
	/// match the reported total; the total kept changing for <see cref="MaxAttempts"/> attempts; or more than
	/// <see cref="MaxPages"/> pages were needed</exception>
	public async Task<IReadOnlyList<Asset>> GetAllPagedAsync(AssetFilter? filter, CancellationToken cancellationToken)
	{
		var pageSize = filter?.PageSize is > 0 ? filter.PageSize.Value : DefaultPageSize;

		return await PagedReader.ReadAllAsync<Asset>(
			async (pageNo, token) =>
			{
				var response = await assetsRefitApi.GetResponseAsync(PageFilter(filter, pageSize, pageNo), token).ConfigureAwait(false);
				return (response.Assets, response.RecordCount);
			},
			asset => asset.Id,
			new PagedReadOptions(pageSize, MaxPages, MaxAttempts, "asset", "assets"),
			cancellationToken).ConfigureAwait(false);
	}

	private static AssetFilter PageFilter(AssetFilter? filter, int pageSize, int pageNo)
		=> (filter ?? new AssetFilter()) with
		{
			Count = null,
			Paginate = true,
			PageSize = pageSize,
			PageNo = pageNo
		};
}