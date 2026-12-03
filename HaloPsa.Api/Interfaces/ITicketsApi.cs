using HaloPsa.Api.Models.Tickets;
using Refit;

namespace HaloPsa.Api.Interfaces;

/// <summary>
/// Interface for Halo Tickets API operations
/// </summary>
public interface ITicketsApi : IPagedListApi<Ticket, TicketFilter, TicketsResponse>
{
	/// <summary>
	/// Get a single ticket by ID
	/// </summary>
	/// <param name="id">The ticket ID</param>
	/// <param name="includeDetails">Whether to include additional details</param>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>The ticket with the specified ID</returns>
	Task<Ticket> GetByIdAsync(int id, bool includeDetails, CancellationToken cancellationToken);

	/// <summary>
	/// Get a single ticket by ID without extra details
	/// </summary>
	/// <param name="id">The ticket ID</param>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>The ticket with the specified ID</returns>
	Task<Ticket> GetByIdAsync(int id, CancellationToken cancellationToken);

	/// <summary>
	/// Create tickets, sent as the array Halo's POST /api/Tickets takes
	/// </summary>
	/// <param name="requests">The ticket creation requests</param>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>The response: <see cref="TicketWriteResponse.Tickets"/> holds every ticket Halo returned, and <see cref="TicketWriteResponse.Ticket"/> (and <see cref="TicketWriteResponse.TicketId"/>) is the first</returns>
	/// <exception cref="System.Text.Json.JsonException">
	/// Halo answered success but the response could not be read; the ticket may have been created, so do not retry.
	/// The message names the ticket id when one could be read.
	/// </exception>
	Task<CreateTicketResponse> CreateAsync(IReadOnlyList<CreateTicketRequest> requests, CancellationToken cancellationToken);

	/// <summary>
	/// Update tickets: Halo has no PUT for a ticket, so an update is the POST a create uses, with each ticket's id in its body
	/// </summary>
	/// <param name="requests">The ticket update requests, each carrying the id of the ticket to update</param>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>The response: <see cref="TicketWriteResponse.Tickets"/> holds every ticket Halo returned, and <see cref="TicketWriteResponse.Ticket"/> (and <see cref="TicketWriteResponse.TicketId"/>) is the first</returns>
	/// <exception cref="System.Text.Json.JsonException">
	/// Halo answered success but the response could not be read; the update may have been applied, so do not retry.
	/// The message names the ticket id when one could be read.
	/// </exception>
	Task<UpdateTicketResponse> UpdateAsync(IReadOnlyList<UpdateTicketRequest> requests, CancellationToken cancellationToken);

	/// <summary>
	/// Delete a ticket
	/// </summary>
	/// <param name="id">The ticket ID to delete</param>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>A task representing the delete operation</returns>
	Task DeleteAsync(int id, CancellationToken cancellationToken);

	/// <summary>
	/// Delete a ticket, recording why
	/// </summary>
	/// <param name="id">The ticket ID to delete</param>
	/// <param name="reason">The reason for the deletion, sent as Halo's <c>reason</c> parameter</param>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>A task representing the delete operation</returns>
	Task DeleteAsync(int id, string reason, CancellationToken cancellationToken);
}

/// <summary>Internal Refit interface for the Tickets API</summary>
public interface ITicketsRefitApi
{
	/// <summary>Gets tickets matching a filter</summary>
	[Get("/api/Tickets")]
	Task<TicketsResponse> GetResponseAsync([Query] TicketFilter? filter, CancellationToken cancellationToken);

	/// <summary>Gets a ticket by ID</summary>
	[Get("/api/Tickets/{id}")]
	Task<Ticket> GetByIdAsync(int id, [Query][AliasAs("includedetails")] bool includeDetails, CancellationToken cancellationToken);

	/// <summary>Gets a ticket by ID without extra details</summary>
	[Get("/api/Tickets/{id}")]
	Task<Ticket> GetByIdAsync(int id, CancellationToken cancellationToken);

	/// <summary>Creates tickets, sent as the array Halo's POST /api/Tickets takes</summary>
	[Post("/api/Tickets")]
	Task<CreateTicketResponse> CreateAsync([Body] IReadOnlyList<CreateTicketRequest> requests, CancellationToken cancellationToken);

	/// <summary>Updates tickets through the POST a create uses, with each ticket's id in its body</summary>
	[Post("/api/Tickets")]
	Task<UpdateTicketResponse> UpdateAsync([Body] IReadOnlyList<UpdateTicketRequest> requests, CancellationToken cancellationToken);

	/// <summary>Deletes a ticket</summary>
	[Delete("/api/Tickets/{id}")]
	Task DeleteAsync(int id, CancellationToken cancellationToken);

	/// <summary>Deletes a ticket, recording why</summary>
	[Delete("/api/Tickets/{id}")]
	Task DeleteAsync(int id, [Query][AliasAs("reason")] string reason, CancellationToken cancellationToken);
}