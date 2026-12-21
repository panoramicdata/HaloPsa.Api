using AwesomeAssertions;
using HaloPsa.Api.Infrastructure;
using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.Agents;
using Refit;
using System.Globalization;
using System.Text.Json;

namespace HaloPsa.Api.Test.Infrastructure;

/// <summary>
/// Covers the Agents client: Halo's parameter names, the two response shapes (a plain array unpaged, <c>results</c> with
/// <c>record_count</c> paged, as a live Halo returned on 2026-12-21), and reading every agent when Halo ignores
/// <c>page_size</c>. No network and no credentials.
/// </summary>
public class AgentsApiWrapperTests
{
	private static AgentsApiWrapper CreateWrapper(CapturingHandler handler)
		=> new(RestService.For<IAgentsRefitApi>(handler.CreateClient()), PagingOptions.Default);

	private static string AgentsJson(int count, int recordCount)
		=> $$"""{"page_no":1,"page_size":999999,"record_count":{{recordCount}},"results":[{{string.Join(',', Enumerable.Range(1, count).Select(id => $$"""{"id":{{id}},"name":"Agent {{id}}"}"""))}}]}""";

	private static int PageNo(HttpRequestMessage request)
		=> int.Parse(CapturingHandler.ParseQuery(request.RequestUri!)["page_no"]!, CultureInfo.InvariantCulture);

	[Fact]
	public async Task GetPageAsync_SendsHalosOwnParameterNames()
	{
		var handler = CapturingHandler.Returning("[]");
		var filter = new AgentFilter
		{
			Search = "smith & co",
			TeamId = 3,
			DepartmentId = 4,
			ClientId = 5,
			IncludeEnabled = true,
			IncludeDisabled = false
		};

		_ = await CreateWrapper(handler).GetPageAsync(filter, CancellationToken.None);

		_ = handler.LastRequest.AbsolutePath.Should().Be("/api/Agent");
		_ = handler.LastRequest.Query.Should().Be(
			"?search=smith%20%26%20co&team_id=3&department_id=4&client_id=5&includeenabled=True&includedisabled=False");
	}

	[Theory]
	[InlineData(false, "?includedetails=False")]
	[InlineData(true, "?includedetails=True")]
	public async Task GetByIdAsync_SendsIncludeDetailsInHalosSpelling(bool includeDetails, string expectedQuery)
	{
		var handler = CapturingHandler.Returning("""{"id":7,"name":"Agent 7"}""");

		var agent = await CreateWrapper(handler).GetByIdAsync(7, includeDetails, CancellationToken.None);

		_ = agent.Id.Should().Be(7);
		_ = handler.LastRequest.AbsolutePath.Should().Be("/api/Agent/7");
		_ = handler.LastRequest.Query.Should().Be(expectedQuery);
	}

	[Fact]
	public async Task GetByIdAsync_WithoutIncludeDetails_DoesNotAskForDetails()
	{
		var handler = CapturingHandler.Returning("""{"id":7}""");

		_ = await CreateWrapper(handler).GetByIdAsync(7, CancellationToken.None);

		_ = handler.LastRequest.Query.Should().Be("?includedetails=False");
	}

	[Fact]
	public void Agent_ReadsTheModelledFieldsAndKeepsTheRest()
	{
		const string json = """
			{"id":12,"name":"Jo Bloggs","firstname":"Jo","surname":"Bloggs","initials":"JB","email":"jo@example.invalid",
			"jobtitle":"Engineer","team":"2nd Line","isdisabled":true,"linemanager":4,"colour":"#ff0000"}
			""";

		var agent = JsonSerializer.Deserialize<Agent>(json)!;

		_ = agent.Should().BeEquivalentTo(new
		{
			Id = 12,
			Name = "Jo Bloggs",
			FirstName = "Jo",
			Surname = "Bloggs",
			Initials = "JB",
			EmailAddress = "jo@example.invalid",
			JobTitle = "Engineer",
			Team = "2nd Line",
			IsDisabled = true,
			LineManagerId = 4
		}, options => options.ExcludingMissingMembers());
		_ = agent.AdditionalProperties!["colour"].GetString().Should().Be("#ff0000");
	}

	[Fact]
	public void AgentsResponse_ReadsAPlainArray_WithNoReportedTotal()
	{
		var response = JsonSerializer.Deserialize<AgentsResponse>("""[{"id":1},{"id":2}]""")!;

		_ = response.Agents.Select(a => a.Id).Should().Equal(1, 2);
		_ = response.RecordCount.Should().Be(0);
	}

	[Fact]
	public void AgentsResponse_ReadsTheResultsWrapper()
	{
		var response = JsonSerializer.Deserialize<AgentsResponse>(AgentsJson(3, 3))!;

		_ = response.Agents.Should().HaveCount(3);
		_ = response.RecordCount.Should().Be(3);
	}

	[Fact]
	public async Task GetAllAsync_WhenHaloIgnoresPageSizeAndReturnsEveryAgentOnPageOne_ReturnsEachOnce()
	{
		var handler = new CapturingHandler(request => PageNo(request) == 1 ? AgentsJson(12, 12) : AgentsJson(0, 0));

		var agents = await CreateWrapper(handler).GetAllAsync(CancellationToken.None);

		_ = agents.Select(a => a.Id).Should().Equal(Enumerable.Range(1, 12));
		_ = handler.Requests.Select(r => r.Query).Should().Equal(
			"?pageinate=True&page_no=1&page_size=100",
			"?pageinate=True&page_no=2&page_size=100");
	}

	[Fact]
	public async Task GetAllAsync_WhenTheTotalIsAnExactMultipleOfThePageSize_EndsOnTheEmptyPage()
	{
		var handler = new CapturingHandler(request =>
		{
			var pageNo = PageNo(request);
			var ids = pageNo <= 2 ? Enumerable.Range(((pageNo - 1) * 100) + 1, 100) : [];
			return $$"""{"record_count":{{(pageNo <= 2 ? 200 : 0)}},"results":[{{string.Join(',', ids.Select(id => $$"""{"id":{{id}}}"""))}}]}""";
		});

		var agents = await CreateWrapper(handler).GetAllAsync(CancellationToken.None);

		_ = agents.Should().HaveCount(200);
		_ = handler.Requests.Should().HaveCount(3);
	}

	[Fact]
	public async Task GetAllAsync_WhenThereAreNoAgents_ReturnsNothingAfterOneRequest()
	{
		var handler = CapturingHandler.Returning(AgentsJson(0, 0));

		var agents = await CreateWrapper(handler).GetAllAsync(CancellationToken.None);

		_ = agents.Should().BeEmpty();
		_ = handler.Requests.Should().ContainSingle();
	}

	[Fact]
	public async Task GetAllAsync_WhenFewerAgentsArriveThanHaloReported_Throws()
	{
		var handler = new CapturingHandler(request => PageNo(request) == 1 ? AgentsJson(10, 12) : AgentsJson(0, 0));

		var act = () => CreateWrapper(handler).GetAllAsync(CancellationToken.None);

		_ = await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*reported 12 agents but 10 were returned*");
	}

	[Fact]
	public async Task GetAllAsync_WhenHaloServesTheSamePageAgain_Throws()
	{
		var handler = CapturingHandler.Returning(AgentsJson(12, 12));

		var act = () => CreateWrapper(handler).GetAllAsync(CancellationToken.None);

		_ = await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*page 2 holding only agents already received*");
	}
}
