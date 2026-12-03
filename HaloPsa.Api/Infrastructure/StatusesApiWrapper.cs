using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.Statuses;

namespace HaloPsa.Api.Infrastructure;

/// <summary>
/// The Statuses API
/// </summary>
/// <param name="refitApi">The underlying Refit client</param>
public class StatusesApiWrapper(IStatusesRefitApi refitApi) : IStatusesApi
{
	/// <inheritdoc />
	public async Task<IReadOnlyList<Status>> GetAllAsync(CancellationToken cancellationToken)
		=> (await GetResponseAsync(cancellationToken).ConfigureAwait(false)).Statuses;

	/// <inheritdoc />
	public Task<StatusesResponse> GetResponseAsync(CancellationToken cancellationToken)
		=> refitApi.GetResponseAsync(cancellationToken);

	/// <inheritdoc />
	public Task<Status> GetByIdAsync(int id, CancellationToken cancellationToken)
		=> GetByIdAsync(id, includeDetails: false, cancellationToken);

	/// <inheritdoc />
	public Task<Status> GetByIdAsync(int id, bool includeDetails, CancellationToken cancellationToken)
		=> refitApi.GetByIdAsync(id, includeDetails, cancellationToken);
}