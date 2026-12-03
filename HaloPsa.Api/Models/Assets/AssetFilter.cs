using Refit;

namespace HaloPsa.Api.Models.Assets;

/// <summary>
/// Filter options for asset queries
/// </summary>
/// <remarks>
/// Every property is sent under the query parameter name Halo itself documents (the <c>[AliasAs]</c> value),
/// because Halo binds parameters case-insensitively but not across underscores.
/// </remarks>
public record AssetFilter : PagedFilter
{
	/// <summary>
	/// Only assets belonging to this client
	/// </summary>
	[AliasAs("client_id")]
	public int? ClientId { get; init; }

	/// <summary>
	/// Only assets at this site
	/// </summary>
	[AliasAs("site_id")]
	public int? SiteId { get; init; }

	/// <summary>
	/// Only assets assigned to this client contract
	/// </summary>
	[AliasAs("contract_id")]
	public int? ContractId { get; init; }

	/// <summary>
	/// Whether to include inactive assets
	/// </summary>
	[AliasAs("includeinactive")]
	public bool? IncludeInactive { get; init; }

	/// <summary>
	/// Filter by assets matching this search string
	/// </summary>
	[AliasAs("search")]
	public string? Search { get; init; }
}
