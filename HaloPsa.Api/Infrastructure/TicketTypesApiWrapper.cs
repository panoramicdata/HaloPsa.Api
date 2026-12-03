using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.TicketTypes;

namespace HaloPsa.Api.Infrastructure;

/// <summary>
/// The Ticket Types API
/// </summary>
/// <param name="ticketTypesRefitApi">The underlying Refit client</param>
public class TicketTypesApiWrapper(ITicketTypesRefitApi ticketTypesRefitApi) : ITicketTypesApi
{
	/// <inheritdoc />
	public Task<IReadOnlyList<TicketType>> GetAllAsync(CancellationToken cancellationToken)
		=> ticketTypesRefitApi.GetAllAsync(cancellationToken);

	/// <inheritdoc />
	public Task<TicketType> GetByIdAsync(int id, CancellationToken cancellationToken)
		=> ticketTypesRefitApi.GetByIdAsync(id, cancellationToken);
}