using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.Agents;

namespace HaloPsa.Api.Infrastructure;

/// <summary>
/// The Agents API. Read-only.
/// </summary>
/// <remarks>
/// Halo has been seen to ignore <c>page_size</c> on <c>GET /api/Agent</c> and return every agent on page 1. Reading to the
/// empty page and checking the total works either way.
/// </remarks>
/// <param name="agentsRefitApi">The underlying Refit client</param>
/// <param name="paging">The paging limits for <c>GetAllAsync</c></param>
public class AgentsApiWrapper(IAgentsRefitApi agentsRefitApi, PagingOptions paging)
	: PagedListApi<Agent, AgentFilter, AgentsResponse>(paging, "agent", "agents", agent => agent.Id), IAgentsApi
{
	/// <inheritdoc />
	protected override Task<AgentsResponse> SendAsync(AgentFilter? filter, CancellationToken cancellationToken)
		=> agentsRefitApi.GetResponseAsync(filter, cancellationToken);

	/// <inheritdoc />
	public Task<Agent> GetByIdAsync(int id, CancellationToken cancellationToken)
		=> GetByIdAsync(id, includeDetails: false, cancellationToken);

	/// <inheritdoc />
	public Task<Agent> GetByIdAsync(int id, bool includeDetails, CancellationToken cancellationToken)
		=> agentsRefitApi.GetByIdAsync(id, includeDetails, cancellationToken);
}
