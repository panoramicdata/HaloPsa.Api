using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models;

namespace HaloPsa.Api.Infrastructure;

/// <summary>
/// The shared implementation of a paged Halo list: <c>GetAllAsync</c> reads every page through
/// <see cref="PagedReader"/>, and <see cref="GetPageAsync"/> sends one request
/// </summary>
/// <typeparam name="TItem">The item type</typeparam>
/// <typeparam name="TFilter">The filter type</typeparam>
/// <typeparam name="TResponse">The response type</typeparam>
/// <param name="paging">The paging limits</param>
/// <param name="itemName">The singular name used in error messages, for example <c>site</c></param>
/// <param name="itemsName">The plural name used in error messages, for example <c>sites</c></param>
/// <param name="idOf">Reads an item's id, so an item seen twice is returned once</param>
public abstract class PagedListApi<TItem, TFilter, TResponse>(
	PagingOptions paging,
	string itemName,
	string itemsName,
	Func<TItem, int> idOf) : IPagedListApi<TItem, TFilter, TResponse>
	where TFilter : PagedFilter, new()
	where TResponse : IListResponse<TItem>
{
	/// <summary>
	/// The paging limits this API reads under
	/// </summary>
	public PagingOptions Paging { get; } = paging ?? throw new ArgumentNullException(nameof(paging));

	/// <summary>
	/// Sends one list request with the filter as given
	/// </summary>
	protected abstract Task<TResponse> SendAsync(TFilter? filter, CancellationToken cancellationToken);

	/// <inheritdoc />
	public Task<IReadOnlyList<TItem>> GetAllAsync(CancellationToken cancellationToken)
		=> GetAllAsync(filter: null, cancellationToken);

	/// <inheritdoc />
	public Task<IReadOnlyList<TItem>> GetAllAsync(TFilter? filter, CancellationToken cancellationToken)
	{
		var pageSize = filter?.PageSize is > 0 ? filter.PageSize.Value : Paging.DefaultPageSize;

		return PagedReader.ReadAllAsync(
			async (pageNo, token) =>
			{
				var response = await SendAsync(PageFilter(filter, pageSize, pageNo), token).ConfigureAwait(false);
				return (response.Items, response.RecordCount);
			},
			idOf,
			new PagedReadOptions(pageSize, Paging.MaxPages, Paging.MaxAttempts, itemName, itemsName),
			cancellationToken);
	}

	/// <inheritdoc />
	public Task<TResponse> GetPageAsync(TFilter? filter, CancellationToken cancellationToken)
		=> SendAsync(filter, cancellationToken);

	// Count is left out because paging decides how many rows come back.
	private static TFilter PageFilter(TFilter? filter, int pageSize, int pageNo)
		=> (TFilter)((PagedFilter)(filter ?? new TFilter()) with
		{
			Count = null,
			Paginate = true,
			PageSize = pageSize,
			PageNo = pageNo
		});
}

/// <summary>
/// The shared implementation of a Halo list that does not page: one request returns the whole list
/// </summary>
/// <typeparam name="TItem">The item type</typeparam>
/// <typeparam name="TFilter">The filter type</typeparam>
/// <typeparam name="TResponse">The response type</typeparam>
public abstract class FilteredListApi<TItem, TFilter, TResponse> : IFilteredListApi<TItem, TFilter, TResponse>
	where TFilter : class
	where TResponse : IListResponse<TItem>
{
	/// <summary>
	/// Sends the list request with the filter as given
	/// </summary>
	protected abstract Task<TResponse> SendAsync(TFilter? filter, CancellationToken cancellationToken);

	/// <inheritdoc />
	public Task<IReadOnlyList<TItem>> GetAllAsync(CancellationToken cancellationToken)
		=> GetAllAsync(filter: null, cancellationToken);

	/// <inheritdoc />
	public async Task<IReadOnlyList<TItem>> GetAllAsync(TFilter? filter, CancellationToken cancellationToken)
		=> (await SendAsync(filter, cancellationToken).ConfigureAwait(false)).Items;

	/// <inheritdoc />
	public Task<TResponse> GetResponseAsync(TFilter? filter, CancellationToken cancellationToken)
		=> SendAsync(filter, cancellationToken);
}