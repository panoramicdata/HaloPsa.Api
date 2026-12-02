using AwesomeAssertions;
using HaloPsa.Api.Infrastructure;
using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.ClientContracts;
using Refit;
using System.Text.Json;

namespace HaloPsa.Api.Test.Infrastructure;

/// <summary>
/// Covers the Client Contracts client: Halo's query parameter names, the by-id read, and paging through the list
/// whether Halo wraps the contracts or returns a plain array. No network and no credentials.
/// </summary>
public class ClientContractsApiWrapperTests
{
	private static ClientContractsApiWrapper CreateWrapper(CapturingHandler handler)
		=> new(RestService.For<IClientContractsRefitApi>(handler.CreateClient()));

	[Fact]
	public async Task GetResponseAsync_SendsHalosOwnParameterNames()
	{
		var handler = CapturingHandler.Returning("""{"contracts":[],"record_count":0}""");
		var filter = new ClientContractFilter
		{
			Count = 10,
			Paginate = true,
			PageNo = 2,
			PageSize = 50,
			ClientId = 21,
			SiteId = 33,
			AssetId = 44,
			IncludeInactive = true,
			ExcludeRenewed = true,
			ContractType = 3,
			Search = "support"
		};

		_ = await CreateWrapper(handler).GetResponseAsync(filter, CancellationToken.None);

		_ = handler.LastRequest.AbsolutePath.Should().Be("/api/ClientContract");
		_ = handler.LastRequest.Query.Should().Be(
			"?count=10&pageinate=True&page_no=2&page_size=50&client_id=21&site_id=33&device_id=44&includeinactive=True&excluderenewed=True&contract_type=3&search=support");
	}

	[Fact]
	public async Task GetByIdAsync_SendsIncludeDetailsInHalosSpelling()
	{
		var handler = CapturingHandler.Returning("""{"id":5,"ref":"C-005"}""");

		var contract = await CreateWrapper(handler).GetByIdAsync(5, includeDetails: true, CancellationToken.None);

		_ = handler.LastRequest.AbsolutePath.Should().Be("/api/ClientContract/5");
		_ = handler.LastRequest.Query.Should().Be("?includedetails=True");
		_ = contract.Ref.Should().Be("C-005");
	}

	[Fact]
	public async Task GetByIdAsync_WithoutIncludeDetails_SendsFalse()
	{
		var handler = CapturingHandler.Returning("""{"id":5}""");

		_ = await CreateWrapper(handler).GetByIdAsync(5, CancellationToken.None);

		_ = handler.LastRequest.Query.Should().Be("?includedetails=False");
	}

	[Fact]
	public async Task ClientContract_ReadsTheCoreFieldsAndKeepsTheRest()
	{
		var handler = CapturingHandler.Returning("""
			{"id":5,"ref":"C-005","refextra":"X","client_id":21,"client_name":"Acme","site_id":33,"site_name":"HQ",
			 "start_date":"2026-01-01T00:00:00","end_date":"2026-12-31T00:00:00","contracttype":2,"contracttype_name":"Support",
			 "contract_status":"Active","status":1,"active":true,"expired":false,"note":"n","periodchargeamount":100.5}
			""");

		var contract = await CreateWrapper(handler).GetByIdAsync(5, includeDetails: true, CancellationToken.None);

		_ = contract.Should().BeEquivalentTo(new
		{
			Id = 5,
			Ref = "C-005",
			RefExtra = "X",
			ClientId = 21,
			ClientName = "Acme",
			SiteId = 33,
			SiteName = "HQ",
			StartDate = new DateTime(2026, 1, 1),
			EndDate = new DateTime(2026, 12, 31),
			ContractType = 2,
			ContractTypeName = "Support",
			ContractStatus = "Active",
			Status = 1,
			Active = true,
			Expired = false,
			Note = "n"
		});
		_ = contract.AdditionalProperties!["periodchargeamount"].GetDouble().Should().Be(100.5);
	}

	[Fact]
	public async Task GetAllPagedAsync_PagesToTheEmptyPageAndKeepsTheCallersFilter()
	{
		var handler = new CapturingHandler(request => WrappedPage(request, total: 5, pageSize: 2));
		var filter = new ClientContractFilter { ClientId = 21, IncludeInactive = true, PageSize = 2, Count = 99, Paginate = false };

		var contracts = await CreateWrapper(handler).GetAllPagedAsync(filter, CancellationToken.None);

		_ = contracts.Select(c => c.Id).Should().Equal(1, 2, 3, 4, 5);
		_ = handler.Requests.Select(r => r.Query).Should().Equal(
			"?pageinate=True&page_no=1&page_size=2&client_id=21&includeinactive=True",
			"?pageinate=True&page_no=2&page_size=2&client_id=21&includeinactive=True",
			"?pageinate=True&page_no=3&page_size=2&client_id=21&includeinactive=True",
			"?pageinate=True&page_no=4&page_size=2&client_id=21&includeinactive=True");
	}

	[Fact]
	public async Task GetAllPagedAsync_WhenHaloReturnsPlainArrays_ReadsAShortLastPageWithoutTreatingItAsAMovedTotal()
	{
		var handler = new CapturingHandler(request =>
		{
			var ids = PageIds(request, total: 5, pageSize: 2);
			return JsonSerializer.Serialize(ids.Select(id => new { id }));
		});

		var contracts = await CreateWrapper(handler).GetAllPagedAsync(new ClientContractFilter { PageSize = 2 }, CancellationToken.None);

		_ = contracts.Select(c => c.Id).Should().Equal(1, 2, 3, 4, 5);
		_ = handler.Requests.Should().HaveCount(4);
	}

	[Fact]
	public async Task GetAllPagedAsync_WhenTheWrapperHasNoRecordCount_ReadsAShortLastPage()
	{
		var handler = new CapturingHandler(request =>
		{
			var ids = PageIds(request, total: 3, pageSize: 2);
			return JsonSerializer.Serialize(new { contracts = ids.Select(id => new { id }) });
		});

		var contracts = await CreateWrapper(handler).GetAllPagedAsync(new ClientContractFilter { PageSize = 2 }, CancellationToken.None);

		_ = contracts.Select(c => c.Id).Should().Equal(1, 2, 3);
	}

	[Fact]
	public async Task GetAllPagedAsync_WhenTheTotalDoesNotMatchTheRowsReturned_Throws()
	{
		var handler = new CapturingHandler(request =>
		{
			var ids = PageIds(request, total: 5, pageSize: 2);
			return JsonSerializer.Serialize(new { contracts = ids.Select(id => new { id }), record_count = ids.Count == 0 ? 0 : 4 });
		});

		var act = () => CreateWrapper(handler).GetAllPagedAsync(new ClientContractFilter { PageSize = 2 }, CancellationToken.None);

		_ = await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*reported 4 client contracts but 5 were returned*");
	}

	private static string WrappedPage(HttpRequestMessage request, int total, int pageSize)
	{
		var ids = PageIds(request, total, pageSize);
		return JsonSerializer.Serialize(new { contracts = ids.Select(id => new { id }), record_count = ids.Count == 0 ? 0 : total });
	}

	private static List<int> PageIds(HttpRequestMessage request, int total, int pageSize)
	{
		var pageNo = int.Parse(CapturingHandler.ParseQuery(request.RequestUri!)["page_no"]!, System.Globalization.CultureInfo.InvariantCulture);
		var first = ((pageNo - 1) * pageSize) + 1;
		return [.. Enumerable.Range(first, Math.Clamp(total - first + 1, 0, pageSize))];
	}
}
