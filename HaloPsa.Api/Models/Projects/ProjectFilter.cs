using Refit;

namespace HaloPsa.Api.Models.Projects;

/// <summary>
/// Filter options for project queries
/// </summary>
/// <remarks>
/// Every property is sent under the query parameter name Halo itself documents (the <c>[AliasAs]</c> value).
/// </remarks>
public record ProjectFilter : PagedFilter
{
	/// <summary>
	/// Only projects for this client
	/// </summary>
	[AliasAs("client_id")]
	public int? ClientId { get; init; }

	/// <summary>
	/// Only projects for this site
	/// </summary>
	[AliasAs("site_id")]
	public int? SiteId { get; init; }

	/// <summary>
	/// Only projects for this user
	/// </summary>
	[AliasAs("user_id")]
	public int? UserId { get; init; }

	/// <summary>
	/// Only projects assigned to this agent
	/// </summary>
	[AliasAs("agent_id")]
	public int? AgentId { get; init; }

	/// <summary>
	/// Only projects with this status
	/// </summary>
	[AliasAs("status_id")]
	public int? StatusId { get; init; }

	/// <summary>
	/// Whether to return only open projects
	/// </summary>
	[AliasAs("open_only")]
	public bool? OpenOnly { get; init; }

	/// <summary>
	/// Whether to return only closed projects
	/// </summary>
	[AliasAs("closed_only")]
	public bool? ClosedOnly { get; init; }

	/// <summary>
	/// Filter by projects matching this search string
	/// </summary>
	[AliasAs("search")]
	public string? Search { get; init; }
}