using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.Assets;

namespace HaloPsa.Api.Infrastructure;

/// <summary>
/// The Assets API
/// </summary>
/// <param name="assetsRefitApi">The underlying Refit client</param>
/// <param name="paging">The paging limits for <c>GetAllAsync</c></param>
public class AssetsApiWrapper(IAssetsRefitApi assetsRefitApi, PagingOptions paging)
	: PagedListApi<Asset, AssetFilter, AssetsResponse>(paging, "asset", "assets", asset => asset.Id), IAssetsApi
{
	/// <inheritdoc />
	protected override Task<AssetsResponse> SendAsync(AssetFilter? filter, CancellationToken cancellationToken)
		=> assetsRefitApi.GetResponseAsync(filter, cancellationToken);

	/// <inheritdoc />
	public Task<Asset> GetByIdAsync(int id, CancellationToken cancellationToken)
		=> assetsRefitApi.GetByIdAsync(id, cancellationToken);
}