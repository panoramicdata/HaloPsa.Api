using Refit;

namespace HaloPsa.Api.Models.Clients;

/// <summary>
/// Filter options for client queries
/// </summary>
/// <remarks>
/// Every property is sent under the query parameter name Halo itself documents (the <c>[AliasAs]</c> value),
/// because Halo binds parameters case-insensitively but not across underscores.
/// </remarks>
public record ClientFilter : PagedFilter
{
	/// <summary>
	/// Whether to include inactive clients
	/// </summary>
	[AliasAs("includeinactive")]
	public bool? IncludeInactive { get; init; }

	/// <summary>
	/// Custom fields to include in the response, as a comma-separated list of custom field IDs
	/// </summary>
	[AliasAs("include_custom_fields")]
	public string? IncludeCustomFields { get; init; }

	/// <summary>
	/// Filter by clients matching this search string
	/// </summary>
	[AliasAs("search")]
	public string? Search { get; init; }

	/// <summary>
	/// Whether to exclude the internal client
	/// </summary>
	[AliasAs("exclude_internal")]
	public bool? ExcludeInternal { get; init; }
}
