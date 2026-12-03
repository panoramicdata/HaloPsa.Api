using HaloPsa.Api.Models;

namespace HaloPsa.Api.Interfaces;

/// <summary>
/// A Halo list endpoint whose <see cref="GetAllAsync(CancellationToken)"/> returns every item
/// </summary>
/// <typeparam name="TItem">The item type</typeparam>
public interface IListApi<TItem>
{
	/// <summary>
	/// Gets every item
	/// </summary>
	Task<IReadOnlyList<TItem>> GetAllAsync(CancellationToken cancellationToken);
}

/// <summary>
/// A Halo list endpoint that does not page: one request returns the whole list
/// </summary>
/// <typeparam name="TItem">The item type</typeparam>
/// <typeparam name="TFilter">The filter type</typeparam>
/// <typeparam name="TResponse">The response type</typeparam>
public interface IFilteredListApi<TItem, in TFilter, TResponse> : IListApi<TItem>
	where TFilter : class
	where TResponse : IListResponse<TItem>
{
	/// <summary>
	/// Gets every item matching the filter
	/// </summary>
	Task<IReadOnlyList<TItem>> GetAllAsync(TFilter? filter, CancellationToken cancellationToken);

	/// <summary>
	/// Gets the response for the filter, as Halo returned it
	/// </summary>
	Task<TResponse> GetResponseAsync(TFilter? filter, CancellationToken cancellationToken);
}

/// <summary>
/// A Halo list endpoint that pages: <c>GetAllAsync</c> reads every page, <see cref="GetPageAsync"/> one request
/// </summary>
/// <typeparam name="TItem">The item type</typeparam>
/// <typeparam name="TFilter">The filter type</typeparam>
/// <typeparam name="TResponse">The response type</typeparam>
public interface IPagedListApi<TItem, TFilter, TResponse> : IListApi<TItem>
	where TFilter : PagedFilter
	where TResponse : IListResponse<TItem>
{
	/// <summary>
	/// Gets every item matching the filter, reading page by page to the end of the list
	/// </summary>
	/// <param name="filter">Filter options, or <see langword="null"/> for every item. Its paging properties are
	/// overridden, except a positive <see cref="PagedFilter.PageSize"/>, which sets the page size.</param>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>Every matching item, each once</returns>
	/// <exception cref="InvalidOperationException">The pages did not add up to a complete list; see
	/// <see cref="PagingOptions"/> for the limits</exception>
	Task<IReadOnlyList<TItem>> GetAllAsync(TFilter? filter, CancellationToken cancellationToken);

	/// <summary>
	/// Sends one request with the filter exactly as given and returns Halo's response
	/// </summary>
	/// <remarks>
	/// Without <see cref="PagedFilter.Paginate"/> set Halo caps the list it returns, so this is not every item.
	/// </remarks>
	Task<TResponse> GetPageAsync(TFilter? filter, CancellationToken cancellationToken);
}