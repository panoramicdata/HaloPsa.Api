namespace HaloPsa.Api.Exceptions;

/// <summary>
/// Exception thrown when a report run returns as many rows as Halo's row cap, so the result may be missing rows
/// </summary>
/// <remarks>
/// Halo's API documents no paging for a report run and does not say how many rows a run would have returned, so a
/// result that reaches the cap cannot be told apart from one that was cut short. Narrow the report (by client or
/// reporting period, where the report is built to use them) and run it again.
/// </remarks>
public sealed class HaloReportTruncatedException : HaloApiException
{
	/// <summary>
	/// The ID of the report whose result may be incomplete
	/// </summary>
	public int? ReportId { get; }

	/// <summary>
	/// The number of rows Halo returned
	/// </summary>
	public int RowCount { get; }

	/// <summary>
	/// The row cap the result reached
	/// </summary>
	public int RowCap { get; }

	/// <summary>
	/// Initializes a new instance of the HaloReportTruncatedException class with a specified error message
	/// </summary>
	/// <param name="message">The message that describes the error</param>
	public HaloReportTruncatedException(string message) : base(message)
	{
	}

	/// <summary>
	/// Initializes a new instance of the HaloReportTruncatedException class with a specified error message and inner exception
	/// </summary>
	/// <param name="message">The message that describes the error</param>
	/// <param name="innerException">The exception that is the cause of the current exception</param>
	public HaloReportTruncatedException(string message, Exception innerException) : base(message, innerException)
	{
	}

	/// <summary>
	/// Initializes a new instance of the HaloReportTruncatedException class for a report and its row counts
	/// </summary>
	/// <param name="message">The message that describes the error</param>
	/// <param name="reportId">The ID of the report</param>
	/// <param name="rowCount">The number of rows Halo returned</param>
	/// <param name="rowCap">The row cap the result reached</param>
	public HaloReportTruncatedException(string message, int reportId, int rowCount, int rowCap) : base(message)
	{
		ReportId = reportId;
		RowCount = rowCount;
		RowCap = rowCap;
	}
}
