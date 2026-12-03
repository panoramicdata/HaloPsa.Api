using HaloPsa.Api.Models.Categories;
using Refit;

namespace HaloPsa.Api.Interfaces;

/// <summary>
/// Interface for Halo Categories API operations
/// </summary>
public interface ICategoriesApi : IFilteredListApi<Category, CategoryFilter, CategoriesResponse>
{
	/// <summary>
	/// Gets a category by ID
	/// </summary>
	Task<Category> GetByIdAsync(int id, CancellationToken cancellationToken);

	/// <summary>
	/// Gets a category by ID, with its details when <paramref name="includeDetails"/> is true
	/// </summary>
	Task<Category> GetByIdAsync(int id, bool includeDetails, CancellationToken cancellationToken);
}

/// <summary>Internal Refit interface for the Categories API</summary>
public interface ICategoriesRefitApi
{
	/// <summary>Gets categories matching a filter</summary>
	[Get("/api/Category")]
	Task<CategoriesResponse> GetResponseAsync([Query] CategoryFilter? filter, CancellationToken cancellationToken);

	/// <summary>Gets a category by ID</summary>
	[Get("/api/Category/{id}")]
	Task<Category> GetByIdAsync(int id, [Query][AliasAs("includedetails")] bool includeDetails, CancellationToken cancellationToken);
}