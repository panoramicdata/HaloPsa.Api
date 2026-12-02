using Refit;

namespace HaloPsa.Api.Models.Assets;

/// <summary>
/// Filter options for asset queries
/// </summary>
/// <remarks>
/// Every property is sent under the query parameter name Halo itself documents (the <c>[AliasAs]</c> value),
/// because Halo binds parameters case-insensitively but not across underscores.
/// </remarks>
public record AssetFilter
{
	/// <summary>
	/// Number of assets to return when not paginating
	/// </summary>
	[AliasAs("count")]
	public int? Count { get; init; }

	/// <summary>
	/// Whether to use pagination
	/// </summary>
	/// <remarks>
	/// Halo spells the parameter <c>pageinate</c>.
	/// </remarks>
	[AliasAs("pageinate")]
	public bool? Paginate { get; init; }

	/// <summary>
	/// Page number to return when paginating (starts at 1)
	/// </summary>
	[AliasAs("page_no")]
	public int? PageNo { get; init; }

	/// <summary>
	/// Page size to use when paginating
	/// </summary>
	[AliasAs("page_size")]
	public int? PageSize { get; init; }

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
