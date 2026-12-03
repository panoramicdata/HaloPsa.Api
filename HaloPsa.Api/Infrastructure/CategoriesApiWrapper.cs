using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.Categories;

namespace HaloPsa.Api.Infrastructure;

/// <summary>
/// The Categories API
/// </summary>
/// <param name="categoriesRefitApi">The underlying Refit client</param>
public class CategoriesApiWrapper(ICategoriesRefitApi categoriesRefitApi)
	: FilteredListApi<Category, CategoryFilter, CategoriesResponse>, ICategoriesApi
{
	/// <inheritdoc />
	protected override Task<CategoriesResponse> SendAsync(CategoryFilter? filter, CancellationToken cancellationToken)
		=> categoriesRefitApi.GetResponseAsync(filter, cancellationToken);

	/// <inheritdoc />
	public Task<Category> GetByIdAsync(int id, CancellationToken cancellationToken)
		=> GetByIdAsync(id, includeDetails: false, cancellationToken);

	/// <inheritdoc />
	public Task<Category> GetByIdAsync(int id, bool includeDetails, CancellationToken cancellationToken)
		=> categoriesRefitApi.GetByIdAsync(id, includeDetails, cancellationToken);
}