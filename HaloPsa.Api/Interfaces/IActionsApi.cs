using HaloPsa.Api.Models.Actions;
using Refit;

namespace HaloPsa.Api.Interfaces;

/// <summary>
/// Interface for reading ticket actions (notes, emails and other history)
/// </summary>
public interface IActionsApi
{
	/// <summary>
	/// Gets every action matching the filter
	/// </summary>
	Task<IReadOnlyList<TicketAction>> GetAllAsync(ActionFilter filter, CancellationToken cancellationToken);

	/// <summary>
	/// Gets the response for the filter, as Halo returned it
	/// </summary>
	Task<ActionsResponse> GetResponseAsync(ActionFilter filter, CancellationToken cancellationToken);

	/// <summary>
	/// Gets every action on a ticket
	/// </summary>
	Task<IReadOnlyList<TicketAction>> GetForTicketAsync(int ticketId, CancellationToken cancellationToken);
}

/// <summary>Internal Refit interface for the Actions API</summary>
public interface IActionsRefitApi
{
	/// <summary>Gets actions matching the filter</summary>
	[Get("/api/Actions")]
	Task<ActionsResponse> GetResponseAsync([Query] ActionFilter filter, CancellationToken cancellationToken);
}