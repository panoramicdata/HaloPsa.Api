using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.Users;

namespace HaloPsa.Api.Infrastructure;

/// <summary>
/// The Users API
/// </summary>
/// <param name="usersRefitApi">The underlying Refit client</param>
/// <param name="paging">The paging limits for <c>GetAllAsync</c></param>
public class UsersApiWrapper(IUsersRefitApi usersRefitApi, PagingOptions paging)
	: PagedListApi<User, UserFilter, UsersResponse>(paging, "user", "users", user => user.Id), IUsersApi
{
	/// <inheritdoc />
	protected override Task<UsersResponse> SendAsync(UserFilter? filter, CancellationToken cancellationToken)
		=> usersRefitApi.GetResponseAsync(filter, cancellationToken);

	/// <inheritdoc />
	public Task<User> GetByIdAsync(int id, CancellationToken cancellationToken)
		=> usersRefitApi.GetByIdAsync(id, cancellationToken);
}