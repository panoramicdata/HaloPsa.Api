using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.ClientContracts;

namespace HaloPsa.Api.Infrastructure;

/// <summary>
/// Wrapper for the Client Contracts API. Read-only.
/// </summary>
/// <param name="clientContractsRefitApi">The underlying Refit client</param>
public class ClientContractsApiWrapper(IClientContractsRefitApi clientContractsRefitApi) : IClientContractsApi
{
	/// <summary>
	/// The page size used by <see cref="GetAllPagedAsync"/> when the filter does not set one
	/// </summary>
	public static int DefaultPageSize { get; } = 100;

	/// <summary>
	/// The most pages <see cref="GetAllPagedAsync"/> will request in one pass before giving up
	/// </summary>
	public static int MaxPages { get; } = 1000;

	/// <summary>
	/// How many times <see cref="GetAllPagedAsync"/> starts the listing again because Halo's reported total changed
	/// part-way through, before giving up
	/// </summary>
	public static int MaxAttempts { get; } = 3;

	/// <inheritdoc />
	public Task<ClientContractsResponse> GetResponseAsync(ClientContractFilter? filter, CancellationToken cancellationToken)
		=> clientContractsRefitApi.GetResponseAsync(filter, cancellationToken);

	/// <summary>
	/// Gets every client contract matching the filter, reading page by page until Halo returns an empty page, and
	/// checks the result against the total Halo reports
	/// </summary>
	/// <remarks>
	/// Pagination is always switched on whatever the filter's <see cref="ClientContractFilter.Paginate"/>,
	/// <see cref="ClientContractFilter.PageNo"/> and <see cref="ClientContractFilter.Count"/> say, and
	/// <see cref="ClientContractFilter.PageSize"/> is used when set and <see cref="DefaultPageSize"/> otherwise. The
	/// paging checks are those described on <see cref="SitesApiWrapper.GetAllPagedAsync"/>.
	/// </remarks>
	/// <param name="filter">Filter options, or <see langword="null"/> for every contract</param>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>Every matching contract</returns>
	/// <exception cref="InvalidOperationException">Halo is ignoring <c>page_no</c>; the collected contracts did not
	/// match the reported total; the total kept changing for <see cref="MaxAttempts"/> attempts; or more than
	/// <see cref="MaxPages"/> pages were needed</exception>
	public async Task<IReadOnlyList<ClientContract>> GetAllPagedAsync(ClientContractFilter? filter, CancellationToken cancellationToken)
	{
		var pageSize = filter?.PageSize is > 0 ? filter.PageSize.Value : DefaultPageSize;

		return await PagedReader.ReadAllAsync<ClientContract>(
			async (pageNo, token) =>
			{
				var response = await clientContractsRefitApi.GetResponseAsync(PageFilter(filter, pageSize, pageNo), token).ConfigureAwait(false);
				return (response.Contracts, response.RecordCount);
			},
			contract => contract.Id,
			new PagedReadOptions(pageSize, MaxPages, MaxAttempts, "client contract", "client contracts"),
			cancellationToken).ConfigureAwait(false);
	}

	/// <inheritdoc />
	public Task<ClientContract> GetByIdAsync(int id, CancellationToken cancellationToken)
		=> GetByIdAsync(id, includeDetails: false, cancellationToken);

	/// <inheritdoc />
	public Task<ClientContract> GetByIdAsync(int id, bool includeDetails, CancellationToken cancellationToken)
		=> clientContractsRefitApi.GetByIdAsync(id, includeDetails, cancellationToken);

	private static ClientContractFilter PageFilter(ClientContractFilter? filter, int pageSize, int pageNo)
		=> (filter ?? new ClientContractFilter()) with
		{
			Count = null,
			Paginate = true,
			PageSize = pageSize,
			PageNo = pageNo
		};
}
