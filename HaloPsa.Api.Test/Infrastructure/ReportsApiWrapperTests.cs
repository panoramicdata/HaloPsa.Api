using AwesomeAssertions;
using HaloPsa.Api.Exceptions;
using HaloPsa.Api.Infrastructure;
using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.Reports;
using Refit;

namespace HaloPsa.Api.Test.Infrastructure;

/// <summary>
/// Covers running a saved report: the route and query string, rows with arbitrary column names, and a report Halo
/// did not run becoming <see cref="HaloReportLoadException"/>. No network and no credentials.
/// </summary>
public class ReportsApiWrapperTests
{
	private const string LoadedReport = """
		{"id":42,"name":"Contract hours","report":{"loaded":true,"load_error":null,"rows":[
			{"Client":"Acme","Hours Used":12.5,"Contract Ref":"C-001"},
			{"Client":"Globex","Hours Used":3,"Contract Ref":null,"Extra Column":true}
		]}}
		""";

	private static ReportsApiWrapper CreateWrapper(CapturingHandler handler)
		=> new(RestService.For<IReportsRefitApi>(handler.CreateClient()));

	private static ReportsApiWrapper CreateWrapper(CapturingHandler handler, int rowCap)
		=> new(RestService.For<IReportsRefitApi>(handler.CreateClient()), rowCap);

	private static string ReportWithRows(int rowCount)
		=> """{"id":42,"report":{"loaded":true,"rows":[""" + string.Join(",", Enumerable.Repeat("""{"A":1}""", rowCount)) + "]}}";

	[Fact]
	public async Task GetReportRowsAsync_WithoutOptions_AsksHaloToRunTheReportAndNothingElse()
	{
		var handler = CapturingHandler.Returning(LoadedReport);

		_ = await CreateWrapper(handler).GetReportRowsAsync(42, CancellationToken.None);

		_ = handler.LastRequest.AbsolutePath.Should().Be("/api/Report/42");
		_ = handler.LastRequest.Query.Should().Be("?loadreport=True");
		_ = handler.Methods.Should().Equal(HttpMethod.Get);
	}

	[Fact]
	public async Task GetReportRowsAsync_WithOptions_SendsTheClientAndPeriodInHalosNamesAndDateForm()
	{
		var handler = CapturingHandler.Returning(LoadedReport);
		var options = new ReportRunOptions
		{
			ClientId = 7,
			ReportingPeriodStartDate = new DateTime(2026, 11, 1),
			ReportingPeriodEndDate = new DateTime(2026, 11, 30, 23, 59, 59)
		};

		_ = await CreateWrapper(handler).GetReportRowsAsync(42, options, CancellationToken.None);

		var query = handler.Query;
		_ = query.AllKeys.Should().Equal("loadreport", "client_id", "reportingperiodstartdate", "reportingperiodenddate");
		_ = query["loadreport"].Should().Be("True");
		_ = query["client_id"].Should().Be("7");
		_ = query["reportingperiodstartdate"].Should().Be("2026-11-01T00:00:00");
		_ = query["reportingperiodenddate"].Should().Be("2026-11-30T23:59:59");
	}

	[Fact]
	public async Task GetReportRowsAsync_ReadsRowsWhateverTheirColumns()
	{
		var handler = CapturingHandler.Returning(LoadedReport);

		var rows = await CreateWrapper(handler).GetReportRowsAsync(42, CancellationToken.None);

		_ = rows.Should().HaveCount(2);
		_ = rows[0]["Client"]!.GetValue<string>().Should().Be("Acme");
		_ = rows[0]["Hours Used"]!.GetValue<decimal>().Should().Be(12.5m);
		_ = rows[0]["Contract Ref"]!.GetValue<string>().Should().Be("C-001");
		_ = rows[1]["Contract Ref"].Should().BeNull();
		_ = rows[1]["Extra Column"]!.GetValue<bool>().Should().BeTrue();
	}

	[Fact]
	public async Task GetReportAsync_ReturnsTheReportWithItsContent()
	{
		var handler = CapturingHandler.Returning(LoadedReport);

		var report = await CreateWrapper(handler).GetReportAsync(42, CancellationToken.None);

		_ = report.Id.Should().Be(42);
		_ = report.Name.Should().Be("Contract hours");
		_ = report.Content!.Loaded.Should().BeTrue();
		_ = report.Content.Rows.Should().HaveCount(2);
	}

	[Fact]
	public async Task GetReportRowsAsync_WhenHaloGivesALoadError_ThrowsWithHalosMessage()
	{
		var handler = CapturingHandler.Returning(
			"""{"id":42,"report":{"loaded":false,"load_error":"Invalid column name 'hours'.","rows":[]}}""");

		var act = () => CreateWrapper(handler).GetReportRowsAsync(42, CancellationToken.None);

		var exception = (await act.Should().ThrowAsync<HaloReportLoadException>()).Which;
		_ = exception.ReportId.Should().Be(42);
		_ = exception.LoadError.Should().Be("Invalid column name 'hours'.");
		_ = exception.Message.Should().Contain("Invalid column name 'hours'.");
	}

	[Fact]
	public async Task GetReportRowsAsync_WhenTheLoadErrorComesWithLoadedTrue_StillThrows()
	{
		var handler = CapturingHandler.Returning("""{"id":42,"report":{"loaded":true,"load_error":"Timeout","rows":[]}}""");

		var act = () => CreateWrapper(handler).GetReportRowsAsync(42, CancellationToken.None);

		_ = (await act.Should().ThrowAsync<HaloReportLoadException>()).Which.LoadError.Should().Be("Timeout");
	}

	[Fact]
	public async Task GetReportRowsAsync_WhenTheReportDidNotLoadAndHaloGaveNoReason_Throws()
	{
		var handler = CapturingHandler.Returning("""{"id":42,"report":{"loaded":false,"rows":[]}}""");

		var act = () => CreateWrapper(handler).GetReportRowsAsync(42, CancellationToken.None);

		var exception = (await act.Should().ThrowAsync<HaloReportLoadException>()).Which;
		_ = exception.ReportId.Should().Be(42);
		_ = exception.LoadError.Should().BeNull();
	}

	[Fact]
	public async Task GetReportRowsAsync_WhenHaloReturnsNoReportContent_Throws()
	{
		var handler = CapturingHandler.Returning("""{"id":42,"name":"Contract hours"}""");

		var act = () => CreateWrapper(handler).GetReportRowsAsync(42, CancellationToken.None);

		_ = await act.Should().ThrowAsync<HaloReportLoadException>().WithMessage("*report 42*");
	}

	[Fact]
	public async Task GetReportRowsAsync_BelowTheRowCap_ReturnsEveryRow()
	{
		var handler = CapturingHandler.Returning(ReportWithRows(2));

		var rows = await CreateWrapper(handler, rowCap: 3).GetReportRowsAsync(42, CancellationToken.None);

		_ = rows.Should().HaveCount(2);
	}

	[Fact]
	public async Task GetReportRowsAsync_AtTheRowCap_ThrowsWithTheReportIdAndCounts()
	{
		var handler = CapturingHandler.Returning(ReportWithRows(3));

		var act = () => CreateWrapper(handler, rowCap: 3).GetReportRowsAsync(42, CancellationToken.None);

		var exception = (await act.Should().ThrowAsync<HaloReportTruncatedException>()).Which;
		_ = exception.ReportId.Should().Be(42);
		_ = exception.RowCount.Should().Be(3);
		_ = exception.RowCap.Should().Be(3);
		_ = exception.Message.Should().Contain("Report 42").And.Contain("3 rows").And.Contain("row cap of 3");
	}

	[Fact]
	public async Task GetReportRowsAsync_AboveTheRowCap_Throws()
	{
		var handler = CapturingHandler.Returning(ReportWithRows(4));

		var act = () => CreateWrapper(handler, rowCap: 3).GetReportRowsAsync(42, CancellationToken.None);

		_ = (await act.Should().ThrowAsync<HaloReportTruncatedException>()).Which.RowCount.Should().Be(4);
	}

	[Fact]
	public async Task GetReportAsync_AtTheRowCap_Throws()
	{
		var handler = CapturingHandler.Returning(ReportWithRows(3));

		var act = () => CreateWrapper(handler, rowCap: 3).GetReportAsync(42, CancellationToken.None);

		_ = await act.Should().ThrowAsync<HaloReportTruncatedException>();
	}

	[Fact]
	public async Task GetReportRowsAsync_AtTheRowCapWithAHaloWarning_IncludesTheWarning()
	{
		var handler = CapturingHandler.Returning("""{"id":42,"_warning":"Row limit reached","report":{"loaded":true,"rows":[{"A":1}]}}""");

		var act = () => CreateWrapper(handler, rowCap: 1).GetReportRowsAsync(42, CancellationToken.None);

		_ = await act.Should().ThrowAsync<HaloReportTruncatedException>().WithMessage("*Row limit reached*");
	}

	[Fact]
	public async Task GetReportRowsAsync_WithTheDefaultCap_Returns49999Rows()
	{
		var handler = CapturingHandler.Returning(ReportWithRows(ReportsApiWrapper.DefaultRowCap - 1));

		var rows = await CreateWrapper(handler).GetReportRowsAsync(42, CancellationToken.None);

		_ = rows.Should().HaveCount(ReportsApiWrapper.DefaultRowCap - 1);
	}

	[Fact]
	public async Task GetReportRowsAsync_WithTheDefaultCap_At50000Rows_Throws()
	{
		var handler = CapturingHandler.Returning(ReportWithRows(ReportsApiWrapper.DefaultRowCap));

		var act = () => CreateWrapper(handler).GetReportRowsAsync(42, CancellationToken.None);

		var exception = (await act.Should().ThrowAsync<HaloReportTruncatedException>()).Which;
		_ = exception.RowCount.Should().Be(50_000);
		_ = exception.RowCap.Should().Be(50_000);
	}

	[Fact]
	public async Task GetReportRowsAsync_WhenRowsIsNull_ReturnsAnEmptyList()
	{
		var handler = CapturingHandler.Returning("""{"id":42,"report":{"loaded":true,"rows":null}}""");

		var rows = await CreateWrapper(handler, rowCap: 1).GetReportRowsAsync(42, CancellationToken.None);

		_ = rows.Should().BeEmpty();
	}

	[Theory]
	[InlineData(0)]
	[InlineData(-1)]
	public void Constructor_WithARowCapThatIsNotPositive_Throws(int rowCap)
	{
		var act = () => new ReportsApiWrapper(RestService.For<IReportsRefitApi>(CapturingHandler.Returning("{}").CreateClient()), rowCap);

		_ = act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("rowCap");
	}

	[Theory]
	[InlineData(0)]
	[InlineData(-1)]
	public void HaloClientOptions_WithAReportRowCapThatIsNotPositive_Throws(int rowCap)
	{
		var act = () => new HaloClientOptions { Account = "a", ClientId = "b", ClientSecret = "c", ReportRowCap = rowCap };

		_ = act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName(nameof(HaloClientOptions.ReportRowCap));
	}

	[Fact]
	public void HaloClientOptions_ReportRowCap_DefaultsTo50000()
		=> new HaloClientOptions { Account = "a", ClientId = "b", ClientSecret = "c" }.ReportRowCap.Should().Be(50_000);

	[Fact]
	public void PsaApi_PassesTheConfiguredRowCapToReports()
	{
		var psa = new PsaApi(CapturingHandler.Returning("{}").CreateClient(), readOnly: true, pagingOptions: null, reportRowCap: 123);

		_ = psa.Reports.RowCap.Should().Be(123);
	}

	[Fact]
	public async Task GetReportRowsAsync_WhenTheReportLoadsWithNoRows_ReturnsAnEmptyList()
	{
		var handler = CapturingHandler.Returning("""{"id":42,"report":{"loaded":true,"rows":[]}}""");

		var rows = await CreateWrapper(handler).GetReportRowsAsync(42, CancellationToken.None);

		_ = rows.Should().BeEmpty();
	}
}
