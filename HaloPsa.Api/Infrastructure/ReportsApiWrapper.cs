using HaloPsa.Api.Exceptions;
using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.Reports;
using System.Globalization;
using System.Text.Json.Nodes;

namespace HaloPsa.Api.Infrastructure;

/// <summary>
/// Wrapper for the Reports API, which runs saved Halo reports and returns their rows. Read-only.
/// </summary>
/// <remarks>
/// Only saved reports are run, by ID. Running ad hoc SQL (<c>POST /api/Report</c> with <c>sql</c>) is deliberately
/// not offered: it is a write to Halo, and it lets a caller run any query the connection's permissions allow.
/// </remarks>
/// <param name="reportsRefitApi">The underlying Refit client</param>
public class ReportsApiWrapper(IReportsRefitApi reportsRefitApi) : IReportsApi
{
	/// <summary>
	/// The format reporting period dates are sent in
	/// </summary>
	public static string DateFormat { get; } = "yyyy-MM-ddTHH:mm:ss";

	/// <inheritdoc />
	public Task<Report> GetReportAsync(int reportId, CancellationToken cancellationToken)
		=> GetReportAsync(reportId, options: null, cancellationToken);

	/// <summary>
	/// Runs a saved report with the given options and returns it with its result
	/// </summary>
	/// <remarks>
	/// Sends <c>GET /api/Report/{id}</c> with <c>loadreport=true</c>, so Halo runs the report. Ad hoc SQL
	/// (<c>POST /api/Report</c>) is not supported.
	/// </remarks>
	/// <param name="reportId">The ID of the saved report</param>
	/// <param name="options">The client and reporting period to run it for, or <see langword="null"/> for its saved settings</param>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>The report, with its rows in <see cref="Report.Content"/></returns>
	/// <exception cref="HaloReportLoadException">Halo returned no result, did not load the report, or gave a
	/// <c>load_error</c></exception>
	public async Task<Report> GetReportAsync(int reportId, ReportRunOptions? options, CancellationToken cancellationToken)
	{
		var report = await reportsRefitApi.GetByIdAsync(
			reportId,
			loadReport: true,
			options?.ClientId,
			FormatDate(options?.ReportingPeriodStartDate),
			FormatDate(options?.ReportingPeriodEndDate),
			cancellationToken).ConfigureAwait(false);

		EnsureLoaded(reportId, report);
		return report;
	}

	/// <inheritdoc />
	public Task<IReadOnlyList<JsonObject>> GetReportRowsAsync(int reportId, CancellationToken cancellationToken)
		=> GetReportRowsAsync(reportId, options: null, cancellationToken);

	/// <summary>
	/// Runs a saved report with the given options and returns its rows
	/// </summary>
	/// <remarks>
	/// Each row is a JSON object keyed by the report's own column names. Ad hoc SQL (<c>POST /api/Report</c>) is
	/// not supported.
	/// </remarks>
	/// <param name="reportId">The ID of the saved report</param>
	/// <param name="options">The client and reporting period to run it for, or <see langword="null"/> for its saved settings</param>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>The report's rows</returns>
	/// <exception cref="HaloReportLoadException">Halo returned no result, did not load the report, or gave a
	/// <c>load_error</c></exception>
	public async Task<IReadOnlyList<JsonObject>> GetReportRowsAsync(int reportId, ReportRunOptions? options, CancellationToken cancellationToken)
	{
		var report = await GetReportAsync(reportId, options, cancellationToken).ConfigureAwait(false);
		return report.Content?.Rows ?? [];
	}

	private static string? FormatDate(DateTime? date)
		=> date?.ToString(DateFormat, CultureInfo.InvariantCulture);

	private static void EnsureLoaded(int reportId, Report report)
	{
		var content = report.Content;
		if (!string.IsNullOrWhiteSpace(content?.LoadError))
		{
			throw new HaloReportLoadException($"Halo could not run report {reportId}: {content.LoadError}", reportId, content.LoadError);
		}

		if (content is null)
		{
			throw new HaloReportLoadException($"Halo returned report {reportId} without running it; no result came back.", reportId, null);
		}

		if (!content.Loaded)
		{
			throw new HaloReportLoadException($"Halo did not load report {reportId} and gave no reason.", reportId, null);
		}
	}
}
