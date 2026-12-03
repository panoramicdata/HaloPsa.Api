using AwesomeAssertions;
using HaloPsa.Api.Infrastructure;
using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.Projects;
using Refit;

namespace HaloPsa.Api.Test.Infrastructure;

/// <summary>
/// Covers the query parameter names <see cref="ProjectFilter"/> puts on the wire. No network and no credentials.
/// </summary>
public class ProjectsApiWrapperTests
{
	private static ProjectsApiWrapper CreateWrapper(CapturingHandler handler)
		=> new(RestService.For<IProjectsRefitApi>(handler.CreateClient()), PagingOptions.Default);

	[Fact]
	public async Task GetPageAsync_SendsHalosOwnParameterNames()
	{
		var handler = CapturingHandler.Returning("""{"tickets":[{"id":1,"summary":"P"}],"record_count":1}""");
		var filter = new ProjectFilter
		{
			ClientId = 21,
			SiteId = 33,
			UserId = 44,
			AgentId = 5,
			StatusId = 6,
			OpenOnly = true,
			ClosedOnly = false,
			Search = "rollout",
			Count = 10,
			Paginate = true,
			PageNo = 2,
			PageSize = 50
		};

		var response = await CreateWrapper(handler).GetPageAsync(filter, CancellationToken.None);

		_ = response.Projects.Should().ContainSingle();
		_ = handler.LastRequest.AbsolutePath.Should().Be("/api/Projects");
		_ = handler.LastRequest.Query.Should().Be(
			"?client_id=21&site_id=33&user_id=44&agent_id=5&status_id=6&open_only=True&closed_only=False&search=rollout&count=10&pageinate=True&page_no=2&page_size=50");
	}
}