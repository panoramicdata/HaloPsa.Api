using Refit;

namespace HaloPsa.Api.Models.Agents;

/// <summary>
/// Filter options for agent queries
/// </summary>
/// <remarks>
/// Every property is sent under the query parameter name Halo itself documents (the <c>[AliasAs]</c> value).
/// </remarks>
public record AgentFilter : PagedFilter
{
	/// <summary>
	/// Filter by agents whose name, email address or telephone number matches this search string
	/// </summary>
	[AliasAs("search")]
	public string? Search { get; init; }

	/// <summary>
	/// Filter by agents in this team
	/// </summary>
	[AliasAs("team_id")]
	public int? TeamId { get; init; }

	/// <summary>
	/// Filter by agents in this department
	/// </summary>
	[AliasAs("department_id")]
	public int? DepartmentId { get; init; }

	/// <summary>
	/// Filter by agents belonging to this client
	/// </summary>
	[AliasAs("client_id")]
	public int? ClientId { get; init; }

	/// <summary>
	/// Whether to include active agents
	/// </summary>
	[AliasAs("includeenabled")]
	public bool? IncludeEnabled { get; init; }

	/// <summary>
	/// Whether to include disabled agents
	/// </summary>
	[AliasAs("includedisabled")]
	public bool? IncludeDisabled { get; init; }
}
