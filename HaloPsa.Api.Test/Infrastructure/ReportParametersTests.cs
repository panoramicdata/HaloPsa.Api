using AwesomeAssertions;
using HaloPsa.Api.Infrastructure;
using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.Reports;
using Refit;

namespace HaloPsa.Api.Test.Infrastructure;

/// <summary>
/// Covers the reporting period and the named parameters on <see cref="ReportRunOptions"/>: the exact query string sent,
/// its encoding, and the names refused before anything is sent. No network and no credentials.
/// </summary>
public class ReportParametersTests
{
	private const string LoadedReport = """{"id":42,"report":{"loaded":true,"rows":[{"A":1}]}}""";

	private static ReportsApiWrapper CreateWrapper(CapturingHandler handler)
		=> new(RestService.For<IReportsRefitApi>(handler.CreateClient()));

	[Fact]
	public async Task GetReportRowsAsync_SendsTheNamedParametersAfterTheDocumentedOnes_InTheirOrder()
	{
		var handler = CapturingHandler.Returning(LoadedReport);
		var options = new ReportRunOptions
		{
			ClientId = 7,
			ReportingPeriodStartDate = new DateTime(2026, 11, 1),
			ReportingPeriodEndDate = new DateTime(2026, 11, 30, 23, 59, 59),
			ReportingPeriod = 3,
			Parameters = new Dictionary<string, string>
			{
				["Filter_Equals_Site"] = "HQ",
				["Filter_StartsWith_Assigned To"] = "Halo User/Agent"
			}
		};

		_ = await CreateWrapper(handler).GetReportRowsAsync(42, options, CancellationToken.None);

		_ = handler.LastRequest.AbsolutePath.Should().Be("/api/Report/42");
		_ = handler.LastRequest.Query.Should().Be(
			"?loadreport=True&client_id=7&reportingperiodstartdate=2026-11-01T00%3A00%3A00&reportingperiodenddate=2026-11-30T23%3A59%3A59"
			+ "&reportingperiod=3&Filter_Equals_Site=HQ&Filter_StartsWith_Assigned%20To=Halo%20User%2FAgent");
	}

	[Fact]
	public async Task GetReportAsync_SendsTheDocumentedOptionsExactlyAsTheEarlierRefitMethodDid()
	{
		var handler = CapturingHandler.Returning(LoadedReport);
		var refit = RestService.For<IReportsRefitApi>(handler.CreateClient());
		var start = new DateTime(2026, 11, 1);
		var end = new DateTime(2026, 11, 30, 23, 59, 59);

		_ = await refit.GetByIdAsync(42, true, 7, start.ToString(ReportsApiWrapper.DateFormat, System.Globalization.CultureInfo.InvariantCulture),
			end.ToString(ReportsApiWrapper.DateFormat, System.Globalization.CultureInfo.InvariantCulture), CancellationToken.None);
		_ = await new ReportsApiWrapper(refit).GetReportAsync(
			42, new ReportRunOptions { ClientId = 7, ReportingPeriodStartDate = start, ReportingPeriodEndDate = end }, CancellationToken.None);

		_ = handler.Requests[1].PathAndQuery.Should().Be(handler.Requests[0].PathAndQuery);
	}

	[Fact]
	public async Task GetReportRowsAsync_EncodesReservedCharactersInNamesAndValues()
	{
		var handler = CapturingHandler.Returning(LoadedReport);
		var options = new ReportRunOptions
		{
			Parameters = new Dictionary<string, string> { ["a&b=c"] = "1+2 & 3=4?#é" }
		};

		_ = await CreateWrapper(handler).GetReportRowsAsync(42, options, CancellationToken.None);

		_ = handler.LastRequest.Query.Should().Be("?loadreport=True&a%26b%3Dc=1%2B2%20%26%203%3D4%3F%23%C3%A9");
		_ = handler.Query["a&b=c"].Should().Be("1+2 & 3=4?#é");
	}

	[Fact]
	public async Task GetReportRowsAsync_WithOnlyAReportingPeriod_SendsItAlone()
	{
		var handler = CapturingHandler.Returning(LoadedReport);

		_ = await CreateWrapper(handler).GetReportRowsAsync(42, new ReportRunOptions { ReportingPeriod = 0 }, CancellationToken.None);

		_ = handler.LastRequest.Query.Should().Be("?loadreport=True&reportingperiod=0");
	}

	[Fact]
	public async Task GetReportRowsAsync_WithAnEmptyParameterList_SendsOnlyLoadReport()
	{
		var handler = CapturingHandler.Returning(LoadedReport);

		_ = await CreateWrapper(handler).GetReportRowsAsync(42, new ReportRunOptions { Parameters = new Dictionary<string, string>() }, CancellationToken.None);

		_ = handler.LastRequest.Query.Should().Be("?loadreport=True");
	}

	[Theory]
	[InlineData("loadreport")]
	[InlineData("client_id")]
	[InlineData("CLIENT_ID")]
	[InlineData("reportingperiod")]
	[InlineData("ReportingPeriodStartDate")]
	[InlineData("reportingperiodenddate")]
	public async Task GetReportRowsAsync_WithAParameterThePackageSendsItself_ThrowsAndSendsNothing(string name)
	{
		var handler = CapturingHandler.Returning(LoadedReport);
		var options = new ReportRunOptions { Parameters = new Dictionary<string, string> { [name] = "1" } };

		var act = () => CreateWrapper(handler).GetReportRowsAsync(42, options, CancellationToken.None);

		_ = (await act.Should().ThrowAsync<ArgumentException>()).WithMessage($"*'{name}' is one the package sends itself*").And.ParamName.Should().Be("options");
		_ = handler.Requests.Should().BeEmpty();
	}

	[Theory]
	[InlineData("")]
	[InlineData("  ")]
	public async Task GetReportRowsAsync_WithABlankParameterName_ThrowsAndSendsNothing(string name)
	{
		var handler = CapturingHandler.Returning(LoadedReport);
		var options = new ReportRunOptions { Parameters = new Dictionary<string, string> { [name] = "1" } };

		var act = () => CreateWrapper(handler).GetReportRowsAsync(42, options, CancellationToken.None);

		_ = await act.Should().ThrowAsync<ArgumentException>().WithMessage("*not blank*");
		_ = handler.Requests.Should().BeEmpty();
	}

	[Fact]
	public async Task GetReportRowsAsync_WithANullParameterValue_ThrowsAndSendsNothing()
	{
		var handler = CapturingHandler.Returning(LoadedReport);
		var options = new ReportRunOptions { Parameters = new Dictionary<string, string> { ["Filter_Equals_Site"] = null! } };

		var act = () => CreateWrapper(handler).GetReportRowsAsync(42, options, CancellationToken.None);

		_ = await act.Should().ThrowAsync<ArgumentException>().WithMessage("*not null*");
		_ = handler.Requests.Should().BeEmpty();
	}

	[Fact]
	public async Task GetReportRowsAsync_WithNamesThatDifferOnlyInCase_ThrowsAndSendsNothing()
	{
		var handler = CapturingHandler.Returning(LoadedReport);
		var options = new ReportRunOptions
		{
			Parameters = new Dictionary<string, string> { ["Filter_Equals_Site"] = "HQ", ["filter_equals_site"] = "Branch" }
		};

		var act = () => CreateWrapper(handler).GetReportRowsAsync(42, options, CancellationToken.None);

		_ = await act.Should().ThrowAsync<ArgumentException>().WithMessage("*'filter_equals_site' is given more than once*");
		_ = handler.Requests.Should().BeEmpty();
	}
}
