using AwesomeAssertions;
using HaloPsa.Api.Infrastructure;
using HaloPsa.Api.Interfaces;
using Refit;

namespace HaloPsa.Api.Test.Infrastructure;

/// <summary>
/// Covers reading a lookup's values: the route and <c>lookupid</c>, the plain array a live Halo returned on 2026-12-21
/// (ids can be 0 or negative, extra columns vary by lookup), and a response that is not a list. No network and no
/// credentials.
/// </summary>
public class LookupsApiWrapperTests
{
	private static LookupsApiWrapper CreateWrapper(CapturingHandler handler)
		=> new(RestService.For<ILookupsRefitApi>(handler.CreateClient()));

	[Fact]
	public async Task GetValuesAsync_SendsTheLookupIdAndNothingElse()
	{
		var handler = CapturingHandler.Returning("[]");

		_ = await CreateWrapper(handler).GetValuesAsync(17, CancellationToken.None);

		_ = handler.LastRequest.PathAndQuery.Should().Be("/api/Lookup?lookupid=17");
		_ = handler.Methods.Should().Equal(HttpMethod.Get);
	}

	[Fact]
	public async Task GetValuesAsync_ReadsEveryValueAndKeepsTheLookupsOwnColumns()
	{
		var handler = CapturingHandler.Returning("""
			[{"lookupid":11,"id":-7,"name":"Unassigned","custom1":""},
			 {"lookupid":11,"id":0,"name":"None"},
			 {"lookupid":11,"id":3,"name":"Gold","value2":"GLD","value2_bool":true,"inactive":true,"sequence":2}]
			""");

		var values = await CreateWrapper(handler).GetValuesAsync(11, CancellationToken.None);

		_ = values.Select(v => (v.LookupId, v.Id, v.Name)).Should().Equal((11, -7, "Unassigned"), (11, 0, "None"), (11, 3, "Gold"));
		_ = values[2].IsInactive.Should().BeTrue();
		_ = values[2].Sequence.Should().Be(2);
		_ = values[2].AdditionalProperties!["value2"].GetString().Should().Be("GLD");
		_ = values[0].IsInactive.Should().BeNull();
	}

	[Fact]
	public async Task GetValuesAsync_WhenTheLookupHasNoValues_ReturnsAnEmptyList()
	{
		var handler = CapturingHandler.Returning("[]");

		var values = await CreateWrapper(handler).GetValuesAsync(9, CancellationToken.None);

		_ = values.Should().BeEmpty();
	}

	[Fact]
	public async Task GetValuesAsync_WhenHaloDoesNotReturnAList_Throws()
	{
		var handler = CapturingHandler.Returning("""{"lookups":[{"id":1}],"record_count":5}""");

		var act = () => CreateWrapper(handler).GetValuesAsync(1, CancellationToken.None);

		_ = await act.Should().ThrowAsync<ApiException>().WithInnerException(typeof(System.Text.Json.JsonException));
	}
}
