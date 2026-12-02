using Refit;

namespace HaloPsa.Api.Models.ClientContracts;

/// <summary>
/// Filter options for client contract queries
/// </summary>
/// <remarks>
/// Every property is sent under the query parameter name Halo itself documents (the <c>[AliasAs]</c> value),
/// because Halo binds parameters case-insensitively but not across underscores.
/// </remarks>
public record ClientContractFilter
{
	/// <summary>
	/// Number of contracts to return when not paginating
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
	/// Only contracts belonging to this client
	/// </summary>
	[AliasAs("client_id")]
	public int? ClientId { get; init; }

	/// <summary>
	/// Only contracts for this site
	/// </summary>
	[AliasAs("site_id")]
	public int? SiteId { get; init; }

	/// <summary>
	/// Only contracts covering this asset
	/// </summary>
	[AliasAs("device_id")]
	public int? AssetId { get; init; }

	/// <summary>
	/// Whether to include inactive contracts
	/// </summary>
	[AliasAs("includeinactive")]
	public bool? IncludeInactive { get; init; }

	/// <summary>
	/// Whether to leave out contracts that have been renewed
	/// </summary>
	[AliasAs("excluderenewed")]
	public bool? ExcludeRenewed { get; init; }

	/// <summary>
	/// Only contracts of this contract type
	/// </summary>
	[AliasAs("contract_type")]
	public int? ContractType { get; init; }

	/// <summary>
	/// Filter by contracts matching this search string
	/// </summary>
	[AliasAs("search")]
	public string? Search { get; init; }
}
