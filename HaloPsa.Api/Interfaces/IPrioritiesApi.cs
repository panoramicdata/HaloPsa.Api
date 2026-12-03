using HaloPsa.Api.Models.Priorities;
using Refit;

namespace HaloPsa.Api.Interfaces;

/// <summary>
/// Interface for Halo Priorities API operations
/// </summary>
public interface IPrioritiesApi : IListApi<Priority>
{
	/// <summary>
	/// Gets the response as Halo returned it
	/// </summary>
	Task<PrioritiesResponse> GetResponseAsync(CancellationToken cancellationToken);

	/// <summary>
	/// Gets a priority by ID
	/// </summary>
	/// <param name="id">The priority record id (a GUID; see <see cref="Priority.Id"/>)</param>
	/// <param name="cancellationToken">Cancellation token</param>
	Task<Priority> GetByIdAsync(string id, CancellationToken cancellationToken);

	/// <summary>
	/// Gets a priority by ID, with its details when <paramref name="includeDetails"/> is true
	/// </summary>
	/// <param name="id">The priority record id (a GUID; see <see cref="Priority.Id"/>)</param>
	/// <param name="includeDetails">Whether to include additional details</param>
	/// <param name="cancellationToken">Cancellation token</param>
	Task<Priority> GetByIdAsync(string id, bool includeDetails, CancellationToken cancellationToken);
}

/// <summary>Internal Refit interface for the Priorities API</summary>
public interface IPrioritiesRefitApi
{
	/// <summary>Gets every priority</summary>
	[Get("/api/Priority")]
	Task<PrioritiesResponse> GetResponseAsync(CancellationToken cancellationToken);

	/// <summary>Gets a priority by ID</summary>
	/// <param name="id">the priority record id (a GUID; see <see cref="Priority.Id"/>)</param>
	/// <param name="includeDetails">Whether to include additional details</param>
	/// <param name="cancellationToken">Cancellation token</param>
	[Get("/api/Priority/{id}")]
	Task<Priority> GetByIdAsync(string id, [Query][AliasAs("includedetails")] bool includeDetails, CancellationToken cancellationToken);
}