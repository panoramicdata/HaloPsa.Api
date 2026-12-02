using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.CustomTables;

namespace HaloPsa.Api.Infrastructure;

/// <summary>
/// Wrapper for the Custom Tables API. Read-only.
/// </summary>
/// <param name="customTablesRefitApi">The underlying Refit client</param>
public class CustomTablesApiWrapper(ICustomTablesRefitApi customTablesRefitApi) : ICustomTablesApi
{
	/// <inheritdoc />
	public Task<IReadOnlyList<CustomTable>> GetAllAsync(CancellationToken cancellationToken)
		=> GetAllAsync(filter: null, cancellationToken);

	/// <inheritdoc />
	public async Task<IReadOnlyList<CustomTable>> GetAllAsync(CustomTableFilter? filter, CancellationToken cancellationToken)
	{
		var response = await GetResponseAsync(filter, cancellationToken).ConfigureAwait(false);
		return response.CustomTables;
	}

	/// <inheritdoc />
	public Task<CustomTablesResponse> GetResponseAsync(CustomTableFilter? filter, CancellationToken cancellationToken)
		=> customTablesRefitApi.GetResponseAsync(filter, cancellationToken);

	/// <inheritdoc />
	public Task<CustomTable> GetByIdAsync(int id, CancellationToken cancellationToken)
		=> GetByIdAsync(id, includeDetails: true, cancellationToken);

	/// <inheritdoc />
	public Task<CustomTable> GetByIdAsync(int id, bool includeDetails, CancellationToken cancellationToken)
		=> customTablesRefitApi.GetByIdAsync(id, includeDetails, cancellationToken);
}
