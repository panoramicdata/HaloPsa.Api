using HaloPsa.Api.Models.Reports;
using Refit;
using System.Text.Json.Nodes;

namespace HaloPsa.Api.Interfaces;

/// <summary>
/// Interface for reporting operations: running saved Halo reports. Read-only.
/// </summary>
/// <remarks>
/// A report run is not paged: Halo documents no paging parameters on <c>GET /api/Report/{id}</c>. A run that returns
/// as many rows as the row cap throws <see cref="Exceptions.HaloReportTruncatedException"/> rather than return a
/// result that may be missing rows.
/// </remarks>
public interface IReportsApi
{
	/// <summary>
	/// Runs a saved report with its saved settings and returns it with its result
	/// </summary>
	Task<Report> GetReportAsync(int reportId, CancellationToken cancellationToken);

	/// <summary>
	/// Runs a saved report with the given options and returns it with its result
	/// </summary>
	Task<Report> GetReportAsync(int reportId, ReportRunOptions? options, CancellationToken cancellationToken);

	/// <summary>
	/// Runs a saved report with its saved settings and returns its rows
	/// </summary>
	Task<IReadOnlyList<JsonObject>> GetReportRowsAsync(int reportId, CancellationToken cancellationToken);

	/// <summary>
	/// Runs a saved report with the given options and returns its rows
	/// </summary>
	Task<IReadOnlyList<JsonObject>> GetReportRowsAsync(int reportId, ReportRunOptions? options, CancellationToken cancellationToken);
}

/// <summary>Internal Refit interface for the Reports API</summary>
public interface IReportsRefitApi
{
	/// <summary>Gets a saved report by ID, running it when <paramref name="loadReport"/> is true</summary>
	/// <param name="id">The report ID</param>
	/// <param name="loadReport">Whether Halo should run the report and return its rows</param>
	/// <param name="clientId">Runs the report for this client, or <see langword="null"/> to leave it out</param>
	/// <param name="reportingPeriodStartDate">The reporting period start, already formatted for Halo</param>
	/// <param name="reportingPeriodEndDate">The reporting period end, already formatted for Halo</param>
	/// <param name="cancellationToken">Cancellation token</param>
	[Get("/api/Report/{id}")]
	Task<Report> GetByIdAsync(
		int id,
		[Query][AliasAs("loadreport")] bool loadReport,
		[Query][AliasAs("client_id")] int? clientId,
		[Query][AliasAs("reportingperiodstartdate")] string? reportingPeriodStartDate,
		[Query][AliasAs("reportingperiodenddate")] string? reportingPeriodEndDate,
		CancellationToken cancellationToken);

	/// <summary>Gets a saved report by ID with the query parameters exactly as given, <c>loadreport</c> included</summary>
	/// <param name="id">The report ID</param>
	/// <param name="query">The query parameters, sent in order, names and values URI-encoded</param>
	/// <param name="cancellationToken">Cancellation token</param>
	[Get("/api/Report/{id}")]
	Task<Report> GetByIdAsync(int id, [Query] IDictionary<string, string> query, CancellationToken cancellationToken);
}
