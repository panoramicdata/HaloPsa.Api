using Refit;

namespace HaloPsa.Api.Models;

/// <summary>
/// The paging parameters shared by every filter for a Halo list endpoint that pages
/// </summary>
/// <remarks>
/// Every property is sent under the query parameter name Halo itself documents (the <c>[AliasAs]</c> value),
/// because Halo binds parameters case-insensitively but not across underscores.
/// </remarks>
public abstract record PagedFilter
{
	/// <summary>
	/// Number of records to return when not paginating
	/// </summary>
	[AliasAs("count")]
	public int? Count { get; init; }

	/// <summary>
	/// Whether to use pagination
	/// </summary>
	/// <remarks>
	/// Without pagination Halo caps the list it returns, however many records exist. Halo spells the parameter
	/// <c>pageinate</c>.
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
}