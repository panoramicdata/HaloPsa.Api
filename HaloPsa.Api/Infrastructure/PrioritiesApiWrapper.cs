using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.Priorities;

namespace HaloPsa.Api.Infrastructure;

/// <summary>
/// The Priorities API
/// </summary>
/// <param name="refitApi">The underlying Refit client</param>
public class PrioritiesApiWrapper(IPrioritiesRefitApi refitApi) : IPrioritiesApi
{
	/// <inheritdoc />
	public async Task<IReadOnlyList<Priority>> GetAllAsync(CancellationToken cancellationToken)
		=> (await GetResponseAsync(cancellationToken).ConfigureAwait(false)).Priorities;

	/// <inheritdoc />
	public Task<PrioritiesResponse> GetResponseAsync(CancellationToken cancellationToken)
		=> refitApi.GetResponseAsync(cancellationToken);

	/// <inheritdoc />
	public Task<Priority> GetByIdAsync(string id, CancellationToken cancellationToken)
		=> GetByIdAsync(id, includeDetails: false, cancellationToken);

	/// <inheritdoc />
	public Task<Priority> GetByIdAsync(string id, bool includeDetails, CancellationToken cancellationToken)
		=> refitApi.GetByIdAsync(id, includeDetails, cancellationToken);
}