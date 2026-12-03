using Refit;

namespace HaloPsa.Api.Models.Categories;

/// <summary>
/// Filter options for category queries
/// </summary>
/// <remarks>
/// Every property is sent under the query parameter name Halo itself documents (the <c>[AliasAs]</c> value).
/// </remarks>
public record CategoryFilter
{
	/// <summary>
	/// Only categories for this ticket type
	/// </summary>
	[AliasAs("tickettype_id")]
	public int? TicketTypeId { get; init; }

	/// <summary>
	/// Only categories for this team
	/// </summary>
	[AliasAs("team_id")]
	public int? TeamId { get; init; }

	/// <summary>
	/// Only categories for this client
	/// </summary>
	[AliasAs("client_id")]
	public int? ClientId { get; init; }
}