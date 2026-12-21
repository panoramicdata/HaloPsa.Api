using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.Feedback;

namespace HaloPsa.Api.Infrastructure;

/// <summary>
/// The Feedback API, which reads customer satisfaction survey responses. Read-only.
/// </summary>
/// <remarks>
/// One request returns every response as a plain array; Halo reports no total, so there is nothing to check the list
/// against. A response that is not an array throws rather than being read as a partial list.
/// </remarks>
/// <param name="feedbackRefitApi">The underlying Refit client</param>
public class FeedbackApiWrapper(IFeedbackRefitApi feedbackRefitApi) : IFeedbackApi
{
	/// <inheritdoc />
	public Task<IReadOnlyList<FeedbackEntry>> GetAllAsync(CancellationToken cancellationToken)
		=> feedbackRefitApi.GetAllAsync(cancellationToken);
}
