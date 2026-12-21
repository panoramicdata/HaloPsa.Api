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
/// <para>Only saved reports are run, by ID. Running ad hoc SQL (<c>POST /api/Report</c> with <c>sql</c>) is deliberately
/// not offered: it is a write to Halo, and it lets a caller run any query the connection's permissions allow.</para>
/// <para>A report run is not paged. Halo's API documents no paging parameters on <c>GET /api/Report/{id}</c> and
/// returns no total row count, so a run that reaches the row cap throws <see cref="HaloReportTruncatedException"/>
/// rather than return a result that may be missing rows.</para>
/// </remarks>
/// <param name="reportsRefitApi">The underlying Refit client</param>
/// <param name="rowCap">The row count at which a run is treated as cut short; see <see cref="DefaultRowCap"/></param>
public class ReportsApiWrapper(IReportsRefitApi reportsRefitApi, int rowCap) : IReportsApi
{
	/// <summary>
	/// The default row cap: 50,000 rows
	/// </summary>
	/// <remarks>
	/// Observed, not documented: a Halo report run came back with exactly 50,000 rows, which looks like Halo's cap.
	/// Halo does not publish the cap, and it may differ between Halo instances or versions; set
	/// <see cref="HaloClientOptions.ReportRowCap"/> if yours differs.
	/// </remarks>
	public static int DefaultRowCap { get; } = 50_000;

	/// <summary>
	/// Initializes a new instance with the <see cref="DefaultRowCap"/>
	/// </summary>
	/// <param name="reportsRefitApi">The underlying Refit client</param>
	public ReportsApiWrapper(IReportsRefitApi reportsRefitApi) : this(reportsRefitApi, DefaultRowCap)
	{
	}

	/// <summary>
	/// The format reporting period dates are sent in
	/// </summary>
	public static string DateFormat { get; } = "yyyy-MM-ddTHH:mm:ss";

	/// <summary>
	/// The row count at which a run is treated as cut short and throws <see cref="HaloReportTruncatedException"/>
	/// </summary>
	public int RowCap { get; } = rowCap > 0
		? rowCap
		: throw new ArgumentOutOfRangeException(nameof(rowCap), rowCap, $"{nameof(rowCap)} must be greater than zero.");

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
	/// <exception cref="HaloReportTruncatedException">The run returned <see cref="RowCap"/> rows or more, so it may be
	/// missing rows</exception>
	/// <exception cref="ArgumentException">A <see cref="ReportRunOptions.Parameters"/> entry is blank, null, one the
	/// package sends itself, or repeated; nothing is sent</exception>
	public async Task<Report> GetReportAsync(int reportId, ReportRunOptions? options, CancellationToken cancellationToken)
	{
		var query = BuildQuery(options ?? new ReportRunOptions());
		var report = await reportsRefitApi.GetByIdAsync(reportId, query, cancellationToken).ConfigureAwait(false);

		EnsureLoaded(reportId, report);
		EnsureBelowRowCap(reportId, report);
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
	/// <exception cref="HaloReportTruncatedException">The run returned <see cref="RowCap"/> rows or more, so it may be
	/// missing rows</exception>
	public async Task<IReadOnlyList<JsonObject>> GetReportRowsAsync(int reportId, ReportRunOptions? options, CancellationToken cancellationToken)
	{
		var report = await GetReportAsync(reportId, options, cancellationToken).ConfigureAwait(false);
		return report.Content?.Rows ?? [];
	}

	private static readonly HashSet<string> _reservedParameterNames = new(
		["loadreport", "client_id", "reportingperiod", "reportingperiodstartdate", "reportingperiodenddate"],
		StringComparer.OrdinalIgnoreCase);

	private static Dictionary<string, string> BuildQuery(ReportRunOptions options)
	{
		var query = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["loadreport"] = bool.TrueString };
		AddIfSet(query, "client_id", options.ClientId);
		AddIfSet(query, "reportingperiodstartdate", FormatDate(options.ReportingPeriodStartDate));
		AddIfSet(query, "reportingperiodenddate", FormatDate(options.ReportingPeriodEndDate));
		AddIfSet(query, "reportingperiod", options.ReportingPeriod);
		AddParameters(query, options);
		return query;
	}

	private static void AddIfSet(Dictionary<string, string> query, string name, int? value)
		=> AddIfSet(query, name, value?.ToString(CultureInfo.InvariantCulture));

	private static void AddIfSet(Dictionary<string, string> query, string name, string? value)
	{
		if (value is not null)
		{
			query[name] = value;
		}
	}

	private static void AddParameters(Dictionary<string, string> query, ReportRunOptions options)
	{
		foreach (var (name, value) in options.Parameters ?? new Dictionary<string, string>())
		{
			if (string.IsNullOrWhiteSpace(name) || value is null)
			{
				throw new ArgumentException("A report parameter needs a name that is not blank and a value that is not null.", nameof(options));
			}

			if (_reservedParameterNames.Contains(name))
			{
				throw new ArgumentException(
					$"The report parameter '{name}' is one the package sends itself; set it through its own {nameof(ReportRunOptions)} property.",
					nameof(options));
			}

			if (!query.TryAdd(name, value))
			{
				throw new ArgumentException(
					$"The report parameter '{name}' is given more than once; Halo reads parameter names without regard to case.",
					nameof(options));
			}
		}
	}

	private static string? FormatDate(DateTime? date)
		=> date?.ToString(DateFormat, CultureInfo.InvariantCulture);

	private void EnsureBelowRowCap(int reportId, Report report)
	{
		var rowCount = report.Content?.Rows?.Count ?? 0;
		if (rowCount < RowCap)
		{
			return;
		}

		var warning = string.IsNullOrWhiteSpace(report.Warning) ? string.Empty : $" Halo's warning: {report.Warning}";
		throw new HaloReportTruncatedException(
			$"Report {reportId} returned {rowCount} rows, reaching the row cap of {RowCap}, so rows may be missing. Halo documents no paging for "
			+ $"report runs: narrow the report, for example by client or reporting period, and run it again.{warning}",
			reportId,
			rowCount,
			RowCap);
	}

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
