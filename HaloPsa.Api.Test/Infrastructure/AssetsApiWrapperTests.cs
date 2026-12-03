using AwesomeAssertions;
using HaloPsa.Api.Infrastructure;
using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.Assets;
using Refit;
using System.Text.Json;

namespace HaloPsa.Api.Test.Infrastructure;

/// <summary>
/// Covers reading assets through <see cref="AssetFilter"/>, including the assets on one contract, and paging
/// through them. No network and no credentials.
/// </summary>
public class AssetsApiWrapperTests
{
	private static AssetsApiWrapper CreateWrapper(CapturingHandler handler)
		=> new(RestService.For<IAssetsRefitApi>(handler.CreateClient()), PagingOptions.Default);

	[Fact]
	public async Task GetPageAsync_SendsHalosOwnParameterNames()
	{
		var handler = CapturingHandler.Returning("""{"assets":[],"record_count":0}""");
		var filter = new AssetFilter
		{
			Count = 10,
			Paginate = true,
			PageNo = 2,
			PageSize = 50,
			ClientId = 21,
			SiteId = 33,
			ContractId = 5,
			IncludeInactive = true,
			Search = "laptop"
		};

		_ = await CreateWrapper(handler).GetPageAsync(filter, CancellationToken.None);

		_ = handler.LastRequest.AbsolutePath.Should().Be("/api/Asset");
		_ = handler.LastRequest.Query.Should().Be(
			"?client_id=21&site_id=33&contract_id=5&includeinactive=True&search=laptop&count=10&pageinate=True&page_no=2&page_size=50");
	}

	[Fact]
	public async Task GetAllAsync_WithoutAFilter_PagesToTheEmptyPage()
	{
		var handler = new CapturingHandler(request =>
			CapturingHandler.ParseQuery(request.RequestUri!)["page_no"] == "1"
				? """{"assets":[{"id":1}],"record_count":1}"""
				: """{"assets":[],"record_count":0}""");

		var assets = await CreateWrapper(handler).GetAllAsync(CancellationToken.None);

		_ = handler.Requests.Should().HaveCount(2);
		_ = handler.LastRequest.AbsolutePath.Should().Be("/api/Asset");
		_ = assets.Should().ContainSingle();
	}

	[Fact]
	public async Task GetAllAsync_ForAContract_PagesToTheEmptyPage()
	{
		var handler = new CapturingHandler(request =>
		{
			var pageNo = int.Parse(CapturingHandler.ParseQuery(request.RequestUri!)["page_no"]!, System.Globalization.CultureInfo.InvariantCulture);
			var first = ((pageNo - 1) * 3) + 1;
			var ids = Enumerable.Range(first, Math.Clamp(7 - first + 1, 0, 3)).ToList();
			return JsonSerializer.Serialize(new { assets = ids.Select(id => new { id }), record_count = ids.Count == 0 ? 0 : 7 });
		});

		var assets = await CreateWrapper(handler).GetAllAsync(new AssetFilter { ContractId = 5, PageSize = 3 }, CancellationToken.None);

		_ = assets.Select(a => a.Id).Should().Equal(1, 2, 3, 4, 5, 6, 7);
		_ = handler.Requests.Select(r => r.Query).Should().Equal(
			"?contract_id=5&pageinate=True&page_no=1&page_size=3",
			"?contract_id=5&pageinate=True&page_no=2&page_size=3",
			"?contract_id=5&pageinate=True&page_no=3&page_size=3",
			"?contract_id=5&pageinate=True&page_no=4&page_size=3");
	}

	[Fact]
	public async Task GetAllAsync_WithNoFilter_UsesTheDefaultPageSize()
	{
		var handler = CapturingHandler.Returning("""{"assets":[],"record_count":0}""");

		var assets = await CreateWrapper(handler).GetAllAsync(filter: null, CancellationToken.None);

		_ = assets.Should().BeEmpty();
		_ = handler.LastRequest.Query.Should().Be($"?pageinate=True&page_no=1&page_size={PagingOptions.Default.DefaultPageSize}");
	}
}
