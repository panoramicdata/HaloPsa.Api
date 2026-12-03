using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.ClientContracts;

namespace HaloPsa.Api.Infrastructure;

/// <summary>
/// The Client Contracts API. Read-only.
/// </summary>
/// <param name="clientContractsRefitApi">The underlying Refit client</param>
/// <param name="paging">The paging limits for <c>GetAllAsync</c></param>
public class ClientContractsApiWrapper(IClientContractsRefitApi clientContractsRefitApi, PagingOptions paging)
	: PagedListApi<ClientContract, ClientContractFilter, ClientContractsResponse>(
		paging, "client contract", "client contracts", contract => contract.Id), IClientContractsApi
{
	/// <inheritdoc />
	protected override Task<ClientContractsResponse> SendAsync(ClientContractFilter? filter, CancellationToken cancellationToken)
		=> clientContractsRefitApi.GetResponseAsync(filter, cancellationToken);

	/// <inheritdoc />
	public Task<ClientContract> GetByIdAsync(int id, CancellationToken cancellationToken)
		=> GetByIdAsync(id, includeDetails: false, cancellationToken);

	/// <inheritdoc />
	public Task<ClientContract> GetByIdAsync(int id, bool includeDetails, CancellationToken cancellationToken)
		=> clientContractsRefitApi.GetByIdAsync(id, includeDetails, cancellationToken);
}