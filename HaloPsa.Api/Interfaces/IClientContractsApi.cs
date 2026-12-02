using HaloPsa.Api.Models.ClientContracts;
using Refit;

namespace HaloPsa.Api.Interfaces;

/// <summary>
/// Interface for client contract operations. Read-only.
/// </summary>
public interface IClientContractsApi
{
	/// <summary>
	/// Gets one response of client contracts matching a filter
	/// </summary>
	Task<ClientContractsResponse> GetResponseAsync(ClientContractFilter? filter, CancellationToken cancellationToken);

	/// <summary>
	/// Gets every client contract matching a filter, paging through the whole list
	/// </summary>
	Task<IReadOnlyList<ClientContract>> GetAllPagedAsync(ClientContractFilter? filter, CancellationToken cancellationToken);

	/// <summary>
	/// Gets a client contract by ID
	/// </summary>
	Task<ClientContract> GetByIdAsync(int id, CancellationToken cancellationToken);

	/// <summary>
	/// Gets a client contract by ID, with its detail when <paramref name="includeDetails"/> is true
	/// </summary>
	Task<ClientContract> GetByIdAsync(int id, bool includeDetails, CancellationToken cancellationToken);
}

/// <summary>Internal Refit interface for the Client Contracts API</summary>
public interface IClientContractsRefitApi
{
	/// <summary>Gets client contracts matching a filter</summary>
	[Get("/api/ClientContract")]
	Task<ClientContractsResponse> GetResponseAsync([Query] ClientContractFilter? filter, CancellationToken cancellationToken);

	/// <summary>Gets a client contract by ID</summary>
	[Get("/api/ClientContract/{id}")]
	Task<ClientContract> GetByIdAsync(int id, [Query][AliasAs("includedetails")] bool includeDetails, CancellationToken cancellationToken);
}
