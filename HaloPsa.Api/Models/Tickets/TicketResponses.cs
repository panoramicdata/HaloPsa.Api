using System.Text.Json.Serialization;

namespace HaloPsa.Api.Models.Tickets;

/// <summary>
/// Response wrapper for ticket collections with pagination support
/// </summary>
public record TicketsResponse : IListResponse<Ticket>
{
	/// <inheritdoc />
	IReadOnlyList<Ticket> IListResponse<Ticket>.Items => Tickets;

	/// <summary>
	/// The list of tickets returned
	/// </summary>
	public required IReadOnlyList<Ticket> Tickets { get; init; } = [];

	/// <summary>
	/// Halo's <c>record_count</c>: the TOTAL number of matching tickets when the request used
	/// <c>pageinate=true</c>, but only the number of tickets in this response when it did not
	/// </summary>
	/// <remarks>
	/// Checked against a live tenant (October 2026): 51 tickets gave <c>record_count: 51</c> paged with a page
	/// size of 1 or 2, and <c>record_count: 2</c> unpaged with <c>count=2</c>. So a total needs pagination.
	/// </remarks>
	[JsonPropertyName("record_count")]
	public int RecordCount { get; init; }

	/// <summary>
	/// Current page number (when using pagination)
	/// </summary>
	[JsonPropertyName("page_no")]
	public int? PageNo { get; init; }

	/// <summary>
	/// Page size used (when using pagination)
	/// </summary>
	[JsonPropertyName("page_size")]
	public int? PageSize { get; init; }

	/// <summary>
	/// Total number of pages available (when using pagination)
	/// </summary>
	public int? PageCount { get; init; }

	/// <summary>
	/// Whether there are more results available
	/// </summary>
	public bool HasMore { get; init; }

	/// <summary>
	/// Whether pagination was used for this response
	/// </summary>
	public bool IsPaginated { get; init; }
}

/// <summary>
/// Response wrapper for a single ticket operation
/// </summary>
public record TicketResponse
{
	/// <summary>
	/// The ticket data
	/// </summary>
	public required Ticket Ticket { get; init; }

	/// <summary>
	/// Whether the operation was successful
	/// </summary>
	public bool Success { get; init; } = true;

	/// <summary>
	/// Any messages or warnings from the operation
	/// </summary>
	public IReadOnlyList<string>? Messages { get; init; }
}

/// <summary>
/// What a ticket create or update answers with
/// </summary>
public abstract record TicketWriteResponse
{
	/// <summary>
	/// The created or updated ticket
	/// </summary>
	public required Ticket Ticket { get; init; }

	/// <summary>
	/// Every ticket Halo returned; <see cref="Ticket"/> is the first
	/// </summary>
	public IReadOnlyList<Ticket> Tickets { get; init; } = [];

	/// <summary>
	/// Whether the operation was successful
	/// </summary>
	/// <remarks>Halo's <c>success</c> when it wraps the ticket as <c>{"ticket":...}</c> and gives a JSON boolean, the string "true" or "false", or 0 or 1; otherwise true, as for a bare ticket or an array. A false value is returned, not thrown, and the ticket Halo sent is still in <see cref="Ticket"/>.</remarks>
	public bool Success { get; init; } = true;

	/// <summary>
	/// Any messages or warnings from the operation
	/// </summary>
	/// <remarks>Halo's <c>messages</c> (an array of strings, or one string) when it wraps the ticket; non-string and blank items are skipped. Null when absent or when none remain.</remarks>
	public IReadOnlyList<string>? Messages { get; init; }

	/// <summary>
	/// The ID of the ticket
	/// </summary>
	public int TicketId => Ticket.Id;
}

/// <summary>
/// Response for ticket creation operations
/// </summary>
[JsonConverter(typeof(CreateTicketResponseConverter))]
public record CreateTicketResponse : TicketWriteResponse;

/// <summary>
/// Response for ticket update operations
/// </summary>
[JsonConverter(typeof(UpdateTicketResponseConverter))]
public record UpdateTicketResponse : TicketWriteResponse;
