using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.Clients;

namespace HaloPsa.Api.Infrastructure;

/// <summary>
/// The Clients API
/// </summary>
/// <param name="clientsRefitApi">The underlying Refit client</param>
/// <param name="paging">The paging limits for <c>GetAllAsync</c></param>
public class ClientsApiWrapper(IClientsRefitApi clientsRefitApi, PagingOptions paging)
	: PagedListApi<Client, ClientFilter, ClientsResponse>(paging, "client", "clients", client => client.Id), IClientsApi
{
	/// <inheritdoc />
	protected override Task<ClientsResponse> SendAsync(ClientFilter? filter, CancellationToken cancellationToken)
		=> clientsRefitApi.GetResponseAsync(filter, cancellationToken);

	/// <inheritdoc />
	public Task<Client> GetByIdAsync(int id, CancellationToken cancellationToken)
		=> clientsRefitApi.GetByIdAsync(id, cancellationToken);

	/// <inheritdoc />
	public Task<Client> GetByIdAsync(int id, bool includeDetails, CancellationToken cancellationToken)
		=> clientsRefitApi.GetByIdAsync(id, includeDetails, cancellationToken);
}