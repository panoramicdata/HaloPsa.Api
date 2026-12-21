using HaloPsa.Api.Models.Feedback;
using Refit;

namespace HaloPsa.Api.Interfaces;

/// <summary>
/// Interface for reading customer satisfaction survey responses. Read-only.
/// </summary>
/// <remarks>
/// <c>GET /api/Feedback</c> takes no documented parameters, and a Halo instance has been seen to ignore paging, count
/// and ticket parameters and return every response, so <see cref="IListApi{TItem}.GetAllAsync"/> sends one request
/// with no filter.
/// </remarks>
public interface IFeedbackApi : IListApi<FeedbackEntry>;

/// <summary>Internal Refit interface for the Feedback API</summary>
public interface IFeedbackRefitApi
{
	/// <summary>Gets every feedback response</summary>
	[Get("/api/Feedback")]
	Task<IReadOnlyList<FeedbackEntry>> GetAllAsync(CancellationToken cancellationToken);
}
