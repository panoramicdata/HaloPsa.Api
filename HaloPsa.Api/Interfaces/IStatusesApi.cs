using HaloPsa.Api.Models.Statuses;
using Refit;

namespace HaloPsa.Api.Interfaces;

/// <summary>
/// Interface for Halo Statuses API operations
/// </summary>
public interface IStatusesApi : IListApi<Status>
{
	/// <summary>
	/// Gets the response as Halo returned it
	/// </summary>
	Task<StatusesResponse> GetResponseAsync(CancellationToken cancellationToken);

	/// <summary>
	/// Gets a status by ID
	/// </summary>
	/// <param name="id">The status id</param>
	/// <param name="cancellationToken">Cancellation token</param>
	Task<Status> GetByIdAsync(int id, CancellationToken cancellationToken);

	/// <summary>
	/// Gets a status by ID, with its details when <paramref name="includeDetails"/> is true
	/// </summary>
	/// <param name="id">The status id</param>
	/// <param name="includeDetails">Whether to include additional details</param>
	/// <param name="cancellationToken">Cancellation token</param>
	Task<Status> GetByIdAsync(int id, bool includeDetails, CancellationToken cancellationToken);
}

/// <summary>Internal Refit interface for the Statuses API</summary>
public interface IStatusesRefitApi
{
	/// <summary>Gets every status</summary>
	[Get("/api/Status")]
	Task<StatusesResponse> GetResponseAsync(CancellationToken cancellationToken);

	/// <summary>Gets a status by ID</summary>
	/// <param name="id">the status ID</param>
	/// <param name="includeDetails">Whether to include additional details</param>
	/// <param name="cancellationToken">Cancellation token</param>
	[Get("/api/Status/{id}")]
	Task<Status> GetByIdAsync(int id, [Query][AliasAs("includedetails")] bool includeDetails, CancellationToken cancellationToken);
}