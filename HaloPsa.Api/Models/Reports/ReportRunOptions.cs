namespace HaloPsa.Api.Models.Reports;

/// <summary>
/// Options for running a saved Halo report
/// </summary>
/// <remarks>
/// Each option that is <see langword="null"/> is left out of the request, so the report runs with the settings saved
/// against it in Halo.
/// </remarks>
public record ReportRunOptions
{
	/// <summary>
	/// Runs the report for this client, sent as <c>client_id</c>
	/// </summary>
	public int? ClientId { get; init; }

	/// <summary>
	/// The start of the reporting period, sent as <c>reportingperiodstartdate</c>
	/// </summary>
	/// <remarks>
	/// Sent as given, with no time zone conversion, in the form Halo uses for its own dates
	/// (<c>yyyy-MM-ddTHH:mm:ss</c>).
	/// </remarks>
	public DateTime? ReportingPeriodStartDate { get; init; }

	/// <summary>
	/// The end of the reporting period, sent as <c>reportingperiodenddate</c>
	/// </summary>
	/// <remarks>
	/// Sent as given, with no time zone conversion, in the form Halo uses for its own dates
	/// (<c>yyyy-MM-ddTHH:mm:ss</c>).
	/// </remarks>
	public DateTime? ReportingPeriodEndDate { get; init; }
}
