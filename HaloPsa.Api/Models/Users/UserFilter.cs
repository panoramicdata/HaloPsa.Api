using Refit;

namespace HaloPsa.Api.Models.Users;

/// <summary>
/// Filter options for user queries
/// </summary>
/// <remarks>
/// Every property is sent under the query parameter name Halo itself documents (the <c>[AliasAs]</c> value),
/// because Halo binds parameters case-insensitively but not across underscores.
/// </remarks>
public record UserFilter : PagedFilter
{
	/// <summary>
	/// Filter by users matching this search string
	/// </summary>
	[AliasAs("search")]
	public string? Search { get; init; }

	/// <summary>
	/// Filter by users belonging to this client
	/// </summary>
	[AliasAs("client_id")]
	public int? ClientId { get; init; }

	/// <summary>
	/// Whether to include inactive users
	/// </summary>
	[AliasAs("includeinactive")]
	public bool? IncludeInactive { get; init; }

	/// <summary>
	/// Whether to exclude users who are agents
	/// </summary>
	[AliasAs("exclude_agents")]
	public bool? ExcludeAgents { get; init; }
}
