using AwesomeAssertions;

namespace HaloPsa.Api.Test;

/// <summary>
/// Read-only checks of the Agents, Lookups and Feedback reads against the sandbox. Every call is a GET.
/// </summary>
[Collection("Integration Tests")]
public class AgentsLookupsFeedbackIntegrationTests(IntegrationTestFixture fixture) : TestBase(fixture)
{
	[Fact]
	public Task Agents_GetAll_ReturnsAgents()
		=> AssertGetAllReturnsEntityListAsync(HaloClient.Psa.Agents.GetAllAsync, agent => agent.Id, agent => agent.Name, "Agent");

	[Fact]
	public async Task Agents_GetAll_ReturnsEachAgentOnce_AndMatchesOneUnpagedPage()
	{
		var agents = await HaloClient.Psa.Agents.GetAllAsync(CancellationToken);
		var unpaged = await HaloClient.Psa.Agents.GetPageAsync(filter: null, CancellationToken);

		_ = agents.Select(a => a.Id).Should().OnlyHaveUniqueItems();
		_ = agents.Select(a => a.Id).Should().BeEquivalentTo(unpaged.Agents.Select(a => a.Id));
	}

	[Fact]
	public async Task Agents_GetById_ReturnsTheAgentAskedFor()
	{
		var first = (await HaloClient.Psa.Agents.GetAllAsync(CancellationToken))[0];

		var agent = await HaloClient.Psa.Agents.GetByIdAsync(first.Id, includeDetails: true, CancellationToken);

		_ = agent.Id.Should().Be(first.Id);
		_ = agent.Name.Should().Be(first.Name);
	}

	[Fact]
	public async Task Lookups_GetValues_ReturnsValuesOfTheLookupAskedFor()
	{
		var values = await HaloClient.Psa.Lookups.GetValuesAsync(1, CancellationToken);

		_ = values.Should().NotBeEmpty();
		_ = values.Should().OnlyContain(value => value.LookupId == 1);
		_ = values.Should().OnlyContain(value => !string.IsNullOrEmpty(value.Name));
	}

	[Fact]
	public async Task Feedback_GetAll_ReturnsResponsesWithTheirTicketAndScore()
	{
		var feedback = await HaloClient.Psa.Feedback.GetAllAsync(CancellationToken);

		_ = feedback.Should().NotBeEmpty();
		_ = feedback.Select(f => f.Id).Should().OnlyHaveUniqueItems();
		_ = feedback.Should().OnlyContain(f => f.Id > 0);
		_ = feedback.Should().Contain(f => f.TicketId > 0 && f.Date != null);
	}
}
