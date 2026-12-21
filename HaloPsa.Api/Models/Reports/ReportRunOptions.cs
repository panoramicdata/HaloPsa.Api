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

	/// <summary>
	/// The reporting period to run the report for, sent as <c>reportingperiod</c>
	/// </summary>
	/// <remarks>
	/// The number of an entry in Halo's reporting period list, 0 being today. Like the dates, Halo applies it only to a
	/// report built to use a reporting period.
	/// </remarks>
	public int? ReportingPeriod { get; init; }

	/// <summary>
	/// Further named query parameters, each sent exactly as given after the parameters above, with its name and value
	/// URI-encoded
	/// </summary>
	/// <remarks>
	/// <para>For parameters Halo takes that this record does not model. Halo documents named report filters for report
	/// links in the form <c>Filter_{FilterType}_{ColumnName}={value}</c> (for example <c>Filter_StartsWith_Assigned To</c>),
	/// keyed by the report's column name. Whether a run through the API applies them has not been verified against a
	/// live Halo, and Halo ignores a parameter it does not recognise without an error, so check a filtered result.</para>
	/// <para>A name that is blank, has a null value, or is one the package sends itself (<c>loadreport</c>,
	/// <c>client_id</c>, <c>reportingperiod</c>, <c>reportingperiodstartdate</c>, <c>reportingperiodenddate</c>, in any
	/// case) throws <see cref="ArgumentException"/> before anything is sent. Halo binds names case-insensitively, so two
	/// names that differ only in case also throw.</para>
	/// </remarks>
	public IReadOnlyDictionary<string, string>? Parameters { get; init; }
}
