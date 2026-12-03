using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.Actions;

namespace HaloPsa.Api.Infrastructure;

/// <summary>
/// Read-only access to ticket actions
/// </summary>
/// <param name="actionsRefitApi">The underlying Refit client</param>
public class ActionsApiWrapper(IActionsRefitApi actionsRefitApi) : IActionsApi
{
	/// <inheritdoc />
	public async Task<IReadOnlyList<TicketAction>> GetAllAsync(ActionFilter filter, CancellationToken cancellationToken)
		=> (await GetResponseAsync(filter, cancellationToken).ConfigureAwait(false)).Actions;

	/// <inheritdoc />
	public Task<ActionsResponse> GetResponseAsync(ActionFilter filter, CancellationToken cancellationToken)
		=> actionsRefitApi.GetResponseAsync(filter, cancellationToken);

	/// <inheritdoc />
	public Task<IReadOnlyList<TicketAction>> GetForTicketAsync(int ticketId, CancellationToken cancellationToken)
		=> GetAllAsync(new ActionFilter { TicketId = ticketId }, cancellationToken);
}