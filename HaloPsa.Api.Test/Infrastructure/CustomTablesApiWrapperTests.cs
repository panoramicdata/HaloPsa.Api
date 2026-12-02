using AwesomeAssertions;
using HaloPsa.Api.Infrastructure;
using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.CustomTables;
using Refit;

namespace HaloPsa.Api.Test.Infrastructure;

/// <summary>
/// Covers the Custom Tables client: Halo's query parameter names, the by-id read with details, and reading a table
/// with its fields and the rows a table field carries. No network and no credentials.
/// </summary>
public class CustomTablesApiWrapperTests
{
	private static CustomTablesApiWrapper CreateWrapper(CapturingHandler handler)
		=> new(RestService.For<ICustomTablesRefitApi>(handler.CreateClient()));

	[Fact]
	public async Task GetAllAsync_WithAFilter_SendsHalosOwnParameterNames()
	{
		var handler = CapturingHandler.Returning("""[{"id":1,"name":"Rates"}]""");

		var tables = await CreateWrapper(handler).GetAllAsync(
			new CustomTableFilter { CustomOnly = true, SystemOnly = false, IsConfig = true, Usage = 2 },
			CancellationToken.None);

		_ = handler.LastRequest.AbsolutePath.Should().Be("/api/CustomTable");
		_ = handler.LastRequest.Query.Should().Be("?customonly=True&systemonly=False&isconfig=True&usage=2");
		_ = tables.Select(t => t.Name).Should().Equal("Rates");
	}

	[Fact]
	public async Task GetAllAsync_WithoutAFilter_SendsNoQuery()
	{
		var handler = CapturingHandler.Returning("[]");

		_ = await CreateWrapper(handler).GetAllAsync(CancellationToken.None);

		_ = handler.LastRequest.PathAndQuery.Should().Be("/api/CustomTable");
	}

	[Fact]
	public async Task GetResponseAsync_ReadsAWrappedList()
	{
		var handler = CapturingHandler.Returning("""{"customtables":[{"id":1,"name":"A"},{"id":2,"name":"B"}],"record_count":2}""");

		var response = await CreateWrapper(handler).GetResponseAsync(filter: null, CancellationToken.None);

		_ = response.CustomTables.Select(t => t.Id).Should().Equal(1, 2);
		_ = response.RecordCount.Should().Be(2);
	}

	[Fact]
	public async Task GetByIdAsync_AsksForDetailsByDefault()
	{
		var handler = CapturingHandler.Returning("""{"id":9,"name":"Rates"}""");

		_ = await CreateWrapper(handler).GetByIdAsync(9, CancellationToken.None);

		_ = handler.LastRequest.AbsolutePath.Should().Be("/api/CustomTable/9");
		_ = handler.LastRequest.Query.Should().Be("?includedetails=True");
	}

	[Fact]
	public async Task GetByIdAsync_ReadsFieldsAndTableRowsAndKeepsUnmodelledData()
	{
		var handler = CapturingHandler.Returning("""
			{"id":9,"name":"Rates","guid":"0f8fad5b-d9cb-469f-a165-70867728950e","db_name":"CTRates","record_count":2,
			 "fields":[{"id":101,"name":"CFRate","label":"Rate","type":1,"inputtype":0},
			           {"id":102,"name":"CFLookup","label":"Lookup","type":6,
			            "table_values":[{"id":1,"fkid":9,"display":"Row one","customfields":[{"id":101,"value":12.5,"display":"12.5"}]}]}],
			 "data":[{"CFRate":12.5},{"CFRate":20}]}
			""");

		var table = await CreateWrapper(handler).GetByIdAsync(9, includeDetails: true, CancellationToken.None);

		_ = table.UniqueId.Should().Be(Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e"));
		_ = table.DbName.Should().Be("CTRates");
		_ = table.RecordCount.Should().Be(2);
		_ = table.Fields!.Select(f => f.Label).Should().Equal("Rate", "Lookup");
		var row = table.Fields![1].TableValues!.Single();
		_ = row.ForeignKeyId.Should().Be(9);
		_ = row.Display.Should().Be("Row one");
		_ = row.CustomFields!.Single().Value!.Value.GetDouble().Should().Be(12.5);
		_ = table.AdditionalProperties!["data"].GetArrayLength().Should().Be(2);
	}
}
