using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.CustomTables;

namespace HaloPsa.Api.Infrastructure;

/// <summary>
/// The Custom Tables API. Read-only.
/// </summary>
/// <param name="customTablesRefitApi">The underlying Refit client</param>
public class CustomTablesApiWrapper(ICustomTablesRefitApi customTablesRefitApi)
	: FilteredListApi<CustomTable, CustomTableFilter, CustomTablesResponse>, ICustomTablesApi
{
	/// <inheritdoc />
	protected override Task<CustomTablesResponse> SendAsync(CustomTableFilter? filter, CancellationToken cancellationToken)
		=> customTablesRefitApi.GetResponseAsync(filter, cancellationToken);

	/// <inheritdoc />
	public Task<CustomTable> GetByIdAsync(int id, CancellationToken cancellationToken)
		=> GetByIdAsync(id, includeDetails: true, cancellationToken);

	/// <inheritdoc />
	public Task<CustomTable> GetByIdAsync(int id, bool includeDetails, CancellationToken cancellationToken)
		=> customTablesRefitApi.GetByIdAsync(id, includeDetails, cancellationToken);
}