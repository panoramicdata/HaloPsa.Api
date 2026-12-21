using AwesomeAssertions;
using HaloPsa.Api.Infrastructure;
using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models;
using System.Globalization;

namespace HaloPsa.Api.Test.Infrastructure;

/// <summary>
/// Runs every paged list API on <see cref="IPsaApi"/> through the same paging checks, built through
/// <see cref="PsaApi"/> so the wiring is covered too. No network and no credentials.
/// </summary>
public class PagedListApisTests
{
	private static readonly Dictionary<string, PagedCase> _cases = new[]
	{
		Case("Clients", "/api/Client", "clients", id => $$"""{"id":{{id}},"name":"C{{id}}"}""", psa => psa.Clients, item => item.Id),
		Case("Users", "/api/Users", "users", id => $$"""{"id":{{id}},"name":"U{{id}}"}""", psa => psa.Users, item => item.Id),
		Case("Sites", "/api/Site", "sites", id => $$"""{"id":{{id}},"name":"S{{id}}"}""", psa => psa.Sites, item => item.Id),
		Case("Assets", "/api/Asset", "assets", id => $$"""{"id":{{id}}}""", psa => psa.Assets, item => item.Id),
		Case("ClientContracts", "/api/ClientContract", "contracts", id => $$"""{"id":{{id}}}""", psa => psa.ClientContracts, item => item.Id),
		Case("Tickets", "/api/Tickets", "tickets", id => $$"""{"id":{{id}},"summary":"T","status_id":1,"client_id":1,"user_id":1}""", psa => psa.Tickets, item => item.Id),
		Case("Projects", "/api/Projects", "tickets", id => $$"""{"id":{{id}},"summary":"P{{id}}"}""", psa => psa.Projects, item => item.Id),
		Case("Agents", "/api/Agent", "results", id => $$"""{"id":{{id}},"name":"A{{id}}"}""", psa => psa.Agents, item => item.Id),
	}.ToDictionary(c => c.Name);

	public static TheoryData<string> PagedApis => [.. _cases.Keys];

	[Theory]
	[MemberData(nameof(PagedApis))]
	public async Task GetAllAsync_ReadsEveryPageInOrderToTheEmptyPage(string api)
	{
		var paged = _cases[api];
		var handler = new CapturingHandler(request => paged.Page(request, total: 250, reportedTotal: 250));

		var ids = await paged.GetAll(CreatePsa(handler, PagingOptions.Default), CancellationToken.None);

		_ = ids.Should().Equal(Enumerable.Range(1, 250));
		_ = handler.Requests.Should().OnlyContain(r => r.AbsolutePath == paged.Path);
		_ = handler.Requests.Select(r => CapturingHandler.ParseQuery(r)["page_no"]).Should().Equal("1", "2", "3", "4");
		_ = handler.Requests.Should().OnlyContain(r => CapturingHandler.ParseQuery(r)["pageinate"] == "True");
		_ = handler.Requests.Should().OnlyContain(r => CapturingHandler.ParseQuery(r)["page_size"] == "100");
		_ = handler.Requests.Should().OnlyContain(r => CapturingHandler.ParseQuery(r)["count"] == null);
	}

	[Theory]
	[MemberData(nameof(PagedApis))]
	public async Task GetAllAsync_WhenTheRowsDoNotMatchTheReportedTotal_Throws(string api)
	{
		var paged = _cases[api];
		var handler = new CapturingHandler(request => paged.Page(request, total: 250, reportedTotal: 200));

		var act = () => paged.GetAll(CreatePsa(handler, PagingOptions.Default), CancellationToken.None);

		_ = await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*reported 200 * but 250 were returned*");
	}

	[Theory]
	[MemberData(nameof(PagedApis))]
	public async Task GetPageAsync_SendsOneRequestWithTheInheritedPagingParametersUnderHalosNames(string api)
	{
		var paged = _cases[api];
		var handler = new CapturingHandler(request => paged.Page(request, total: 100, reportedTotal: 100));

		var count = await paged.GetPage(CreatePsa(handler, PagingOptions.Default), CancellationToken.None);

		_ = count.Should().Be(30);
		var query = CapturingHandler.ParseQuery(handler.Requests.Should().ContainSingle().Subject);
		_ = query["count"].Should().Be("7");
		_ = query["pageinate"].Should().Be("True");
		_ = query["page_no"].Should().Be("2");
		_ = query["page_size"].Should().Be("30");
	}

	[Theory]
	[MemberData(nameof(PagedApis))]
	public async Task GetAllAsync_UsesTheConfiguredDefaultPageSizeAndPageLimit(string api)
	{
		var paged = _cases[api];
		var handler = new CapturingHandler(request => paged.Page(request, total: 1000, reportedTotal: 1000));

		var act = () => paged.GetAll(CreatePsa(handler, new PagingOptions { DefaultPageSize = 25, MaxPages = 2 }), CancellationToken.None);

		_ = await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*after 2 pages of up to 25*");
		_ = handler.Requests.Should().OnlyContain(r => CapturingHandler.ParseQuery(r)["page_size"] == "25");
	}

	[Fact]
	public void EveryPagedListApiOnPsa_IsCoveredByTheTheoryData()
	{
		var pagedProperties = typeof(IPsaApi).GetProperties()
			.Where(property => property.PropertyType.GetInterfaces()
				.Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IPagedListApi<,,>)))
			.Select(property => property.Name);

		_ = _cases.Keys.Should().BeEquivalentTo(pagedProperties);
	}

	[Fact]
	public void HaloClient_PassesItsPagingOptionsToEveryPagedApi()
	{
		var paging = new PagingOptions { DefaultPageSize = 40 };
		using var client = new HaloClient(new HaloClientOptions
		{
			Account = "test",
			ClientId = "11111111-1111-1111-1111-111111111111",
			ClientSecret = "11111111-1111-1111-1111-111111111111-11111111-1111-1111-1111-111111111111",
			Paging = paging
		});

		var apis = typeof(IPsaApi).GetProperties()
			.Select(property => property.GetValue(client.Psa))
			.Where(api => api?.GetType().GetProperty("Paging") is not null)
			.ToList();

		_ = apis.Should().HaveCount(_cases.Count);
		_ = apis.Should().OnlyContain(api => ReferenceEquals(api!.GetType().GetProperty("Paging")!.GetValue(api), paging));
	}

	[Theory]
	[InlineData(0)]
	[InlineData(-1)]
	public void PagingOptions_RefusesALimitThatIsNotPositive(int value)
	{
		_ = new Func<PagingOptions>(() => new PagingOptions { DefaultPageSize = value }).Should().Throw<ArgumentOutOfRangeException>();
		_ = new Func<PagingOptions>(() => new PagingOptions { MaxPages = value }).Should().Throw<ArgumentOutOfRangeException>();
		_ = new Func<PagingOptions>(() => new PagingOptions { MaxAttempts = value }).Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void PagingOptions_DefaultsMatchThePreviousLimits()
	{
		_ = PagingOptions.Default.Should().BeEquivalentTo(new { DefaultPageSize = 100, MaxPages = 1000, MaxAttempts = 3 });
		_ = new HaloClientOptions { Account = "a", ClientId = "b", ClientSecret = "c" }.Paging.Should().BeSameAs(PagingOptions.Default);
	}

	private static PsaApi CreatePsa(CapturingHandler handler, PagingOptions paging)
		=> new(handler.CreateClient(), readOnly: false, paging);

	private static PagedCase Case<TItem, TFilter, TResponse>(
		string name,
		string path,
		string itemsKey,
		Func<int, string> itemJson,
		Func<IPsaApi, IPagedListApi<TItem, TFilter, TResponse>> select,
		Func<TItem, int> idOf)
		where TFilter : PagedFilter, new()
		where TResponse : IListResponse<TItem>
		=> new(
			name,
			path,
			itemsKey,
			itemJson,
			async (psa, cancellationToken) => [.. (await select(psa).GetAllAsync(cancellationToken)).Select(idOf)],
			async (psa, cancellationToken) =>
			{
				var filter = (TFilter)((PagedFilter)new TFilter() with { Count = 7, Paginate = true, PageNo = 2, PageSize = 30 });
				return (await select(psa).GetPageAsync(filter, cancellationToken)).Items.Count;
			});

	private sealed record PagedCase(
		string Name,
		string Path,
		string ItemsKey,
		Func<int, string> ItemJson,
		Func<IPsaApi, CancellationToken, Task<List<int>>> GetAll,
		Func<IPsaApi, CancellationToken, Task<int>> GetPage)
	{
		/// <summary>
		/// Serves the page the request asks for out of <paramref name="total"/> items, with Halo's record_count
		/// set to <paramref name="reportedTotal"/> on every page that has rows and 0 past the end
		/// </summary>
		public string Page(HttpRequestMessage request, int total, int reportedTotal)
		{
			var query = CapturingHandler.ParseQuery(request.RequestUri!);
			var pageNo = int.Parse(query["page_no"] ?? "1", CultureInfo.InvariantCulture);
			var pageSize = int.Parse(query["page_size"] ?? "100", CultureInfo.InvariantCulture);
			var skipped = (pageNo - 1) * pageSize;
			var ids = Enumerable.Range(skipped + 1, Math.Clamp(total - skipped, 0, pageSize)).ToList();
			var items = string.Join(',', ids.Select(ItemJson));
			return $$"""{"{{ItemsKey}}":[{{items}}],"record_count":{{(ids.Count == 0 ? 0 : reportedTotal)}}}""";
		}
	}
}