using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.Projects;

namespace HaloPsa.Api.Infrastructure;

/// <summary>
/// The Projects API
/// </summary>
/// <param name="projectsRefitApi">The underlying Refit client</param>
/// <param name="paging">The paging limits for <c>GetAllAsync</c></param>
public class ProjectsApiWrapper(IProjectsRefitApi projectsRefitApi, PagingOptions paging)
	: PagedListApi<Project, ProjectFilter, ProjectsResponse>(paging, "project", "projects", project => project.Id), IProjectsApi
{
	/// <inheritdoc />
	protected override Task<ProjectsResponse> SendAsync(ProjectFilter? filter, CancellationToken cancellationToken)
		=> projectsRefitApi.GetResponseAsync(filter, cancellationToken);

	/// <inheritdoc />
	public Task<Project> GetByIdAsync(int id, CancellationToken cancellationToken)
		=> projectsRefitApi.GetByIdAsync(id, cancellationToken);
}