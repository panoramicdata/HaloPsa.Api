using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.Teams;

namespace HaloPsa.Api.Infrastructure;

/// <summary>
/// The Teams API
/// </summary>
/// <param name="refitApi">The underlying Refit client</param>
public class TeamsApiWrapper(ITeamsRefitApi refitApi) : ITeamsApi
{
	/// <inheritdoc />
	public async Task<IReadOnlyList<Team>> GetAllAsync(CancellationToken cancellationToken)
		=> (await GetResponseAsync(cancellationToken).ConfigureAwait(false)).Teams;

	/// <inheritdoc />
	public Task<TeamsResponse> GetResponseAsync(CancellationToken cancellationToken)
		=> refitApi.GetResponseAsync(cancellationToken);

	/// <inheritdoc />
	public Task<Team> GetByIdAsync(int id, CancellationToken cancellationToken)
		=> GetByIdAsync(id, includeDetails: false, cancellationToken);

	/// <inheritdoc />
	public Task<Team> GetByIdAsync(int id, bool includeDetails, CancellationToken cancellationToken)
		=> refitApi.GetByIdAsync(id, includeDetails, cancellationToken);
}