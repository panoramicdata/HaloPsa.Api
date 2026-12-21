using AwesomeAssertions;
using HaloPsa.Api.Infrastructure;
using HaloPsa.Api.Models.Assets;
using HaloPsa.Api.Models.ClientContracts;

namespace HaloPsa.Api.Test.Infrastructure;

/// <summary>
/// Proves the report, contract, asset and custom table reads are wired onto <c>Psa</c> and still reach Halo through a
/// read-only connection, because they are GETs. No network and no credentials.
/// </summary>
public class NewReadApisReadOnlyTests
{
	private static (PsaApi Psa, CapturingHandler Handler) CreateReadOnlyPsa(Func<HttpRequestMessage, string> respond)
	{
		var options = new HaloClientOptions
		{
			Account = "contoso",
			ClientId = "11111111-2222-3333-4444-555555555555",
			ClientSecret = "secret",
			IsReadOnly = true
		};
		var handler = new CapturingHandler(respond);
		var httpClient = new HttpClient(new ReadOnlyHandler(options) { InnerHandler = handler })
		{
			BaseAddress = new Uri("https://contoso.halopsa.com")
		};

		return (new PsaApi(httpClient, options.IsReadOnly), handler);
	}

	[Fact]
	public async Task Reports_GetReportRows_IsSentOnAReadOnlyConnection()
	{
		var (psa, handler) = CreateReadOnlyPsa(_ => """{"id":1,"report":{"loaded":true,"rows":[{"a":1}]}}""");

		var rows = await psa.Reports.GetReportRowsAsync(1, CancellationToken.None);

		_ = rows.Should().ContainSingle();
		_ = handler.Methods.Should().Equal(HttpMethod.Get);
	}

	[Fact]
	public async Task ClientContracts_GetAll_IsSentOnAReadOnlyConnection()
	{
		var (psa, handler) = CreateReadOnlyPsa(request => request.RequestUri!.Query.Contains("page_no=1", StringComparison.Ordinal)
			? """{"contracts":[{"id":1}],"record_count":1}"""
			: """{"contracts":[],"record_count":0}""");

		var contracts = await psa.ClientContracts.GetAllAsync(new ClientContractFilter { ClientId = 3 }, CancellationToken.None);

		_ = contracts.Should().ContainSingle();
		_ = handler.Methods.Should().OnlyContain(method => method == HttpMethod.Get);
	}

	[Fact]
	public async Task Assets_GetAll_IsSentOnAReadOnlyConnection()
	{
		var (psa, handler) = CreateReadOnlyPsa(request => request.RequestUri!.Query.Contains("page_no=1", StringComparison.Ordinal)
			? """{"assets":[{"id":1}],"record_count":1}"""
			: """{"assets":[],"record_count":0}""");

		var assets = await psa.Assets.GetAllAsync(new AssetFilter { ContractId = 5 }, CancellationToken.None);

		_ = assets.Should().ContainSingle();
		_ = handler.Methods.Should().OnlyContain(method => method == HttpMethod.Get);
	}

	[Fact]
	public async Task AgentsLookupsAndFeedback_AreWiredOntoPsaAndSentOnAReadOnlyConnection()
	{
		var (psa, handler) = CreateReadOnlyPsa(request => request.RequestUri!.AbsolutePath switch
		{
			"/api/Agent" => request.RequestUri.Query.Contains("page_no=1", StringComparison.Ordinal)
				? """{"results":[{"id":1}],"record_count":1}"""
				: """{"results":[],"record_count":0}""",
			"/api/Agent/1" => """{"id":1}""",
			_ => """[{"id":1,"lookupid":4}]"""
		});

		var agents = await psa.Agents.GetAllAsync(CancellationToken.None);
		var agent = await psa.Agents.GetByIdAsync(1, CancellationToken.None);
		var values = await psa.Lookups.GetValuesAsync(4, CancellationToken.None);
		var feedback = await psa.Feedback.GetAllAsync(CancellationToken.None);

		_ = agents.Should().ContainSingle();
		_ = agent.Id.Should().Be(1);
		_ = values.Should().ContainSingle();
		_ = feedback.Should().ContainSingle();
		_ = handler.Requests.Select(r => r.AbsolutePath).Should().Equal("/api/Agent", "/api/Agent", "/api/Agent/1", "/api/Lookup", "/api/Feedback");
		_ = handler.Methods.Should().OnlyContain(method => method == HttpMethod.Get);
	}

	[Fact]
	public async Task CustomTables_GetAllAndGetById_AreSentOnAReadOnlyConnection()
	{
		var (psa, handler) = CreateReadOnlyPsa(request => request.RequestUri!.AbsolutePath.EndsWith("/9", StringComparison.Ordinal)
			? """{"id":9}"""
			: """[{"id":9}]""");

		_ = await psa.CustomTables.GetAllAsync(CancellationToken.None);
		var table = await psa.CustomTables.GetByIdAsync(9, CancellationToken.None);

		_ = table.Id.Should().Be(9);
		_ = handler.Methods.Should().Equal(HttpMethod.Get, HttpMethod.Get);
	}
}
