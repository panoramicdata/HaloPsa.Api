using HaloPsa.Api.Models.Teams;
using Refit;

namespace HaloPsa.Api.Interfaces;

/// <summary>
/// Interface for Halo Teams API operations
/// </summary>
public interface ITeamsApi : IListApi<Team>
{
	/// <summary>
	/// Gets the response as Halo returned it
	/// </summary>
	Task<TeamsResponse> GetResponseAsync(CancellationToken cancellationToken);

	/// <summary>
	/// Gets a team by ID
	/// </summary>
	/// <param name="id">The team id</param>
	/// <param name="cancellationToken">Cancellation token</param>
	Task<Team> GetByIdAsync(int id, CancellationToken cancellationToken);

	/// <summary>
	/// Gets a team by ID, with its details when <paramref name="includeDetails"/> is true
	/// </summary>
	/// <param name="id">The team id</param>
	/// <param name="includeDetails">Whether to include additional details</param>
	/// <param name="cancellationToken">Cancellation token</param>
	Task<Team> GetByIdAsync(int id, bool includeDetails, CancellationToken cancellationToken);
}

/// <summary>Internal Refit interface for the Teams API</summary>
public interface ITeamsRefitApi
{
	/// <summary>Gets every team</summary>
	[Get("/api/Team")]
	Task<TeamsResponse> GetResponseAsync(CancellationToken cancellationToken);

	/// <summary>Gets a team by ID</summary>
	/// <param name="id">the team ID</param>
	/// <param name="includeDetails">Whether to include additional details</param>
	/// <param name="cancellationToken">Cancellation token</param>
	[Get("/api/Team/{id}")]
	Task<Team> GetByIdAsync(int id, [Query][AliasAs("includedetails")] bool includeDetails, CancellationToken cancellationToken);
}