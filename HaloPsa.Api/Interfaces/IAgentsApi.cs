using HaloPsa.Api.Models.Agents;
using Refit;

namespace HaloPsa.Api.Interfaces;

/// <summary>
/// Interface for agent operations. Read-only.
/// </summary>
public interface IAgentsApi : IPagedListApi<Agent, AgentFilter, AgentsResponse>
{
	/// <summary>
	/// Gets an agent by ID
	/// </summary>
	Task<Agent> GetByIdAsync(int id, CancellationToken cancellationToken);

	/// <summary>
	/// Gets an agent by ID, with its details when <paramref name="includeDetails"/> is true
	/// </summary>
	Task<Agent> GetByIdAsync(int id, bool includeDetails, CancellationToken cancellationToken);
}

/// <summary>Internal Refit interface for the Agents API</summary>
public interface IAgentsRefitApi
{
	/// <summary>Gets agents matching a filter</summary>
	[Get("/api/Agent")]
	Task<AgentsResponse> GetResponseAsync([Query] AgentFilter? filter, CancellationToken cancellationToken);

	/// <summary>Gets an agent by ID</summary>
	[Get("/api/Agent/{id}")]
	Task<Agent> GetByIdAsync(int id, [Query][AliasAs("includedetails")] bool includeDetails, CancellationToken cancellationToken);
}
