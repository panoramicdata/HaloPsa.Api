using Refit;

namespace HaloPsa.Api.Models.CustomTables;

/// <summary>
/// Filter options for custom table queries
/// </summary>
/// <remarks>
/// Every property is sent under the query parameter name Halo itself documents (the <c>[AliasAs]</c> value).
/// </remarks>
public record CustomTableFilter
{
	/// <summary>
	/// Whether to return only the tables created in this Halo installation, leaving out Halo's own
	/// </summary>
	[AliasAs("customonly")]
	public bool? CustomOnly { get; init; }

	/// <summary>
	/// Whether to return only Halo's own tables
	/// </summary>
	[AliasAs("systemonly")]
	public bool? SystemOnly { get; init; }

	/// <summary>
	/// Whether to return only configuration tables
	/// </summary>
	[AliasAs("isconfig")]
	public bool? IsConfig { get; init; }

	/// <summary>
	/// Only tables with this usage
	/// </summary>
	[AliasAs("usage")]
	public int? Usage { get; init; }
}
