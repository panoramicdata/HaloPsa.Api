namespace HaloPsa.Api.Exceptions;

/// <summary>
/// Exception thrown when Halo answers a report run without running the report, for example because its SQL failed
/// </summary>
public sealed class HaloReportLoadException : HaloApiException
{
	/// <summary>
	/// The ID of the report that did not load
	/// </summary>
	public int? ReportId { get; }

	/// <summary>
	/// Halo's <c>load_error</c> message, or <see langword="null"/> when Halo gave none
	/// </summary>
	public string? LoadError { get; }

	/// <summary>
	/// Initializes a new instance of the HaloReportLoadException class with a specified error message
	/// </summary>
	/// <param name="message">The message that describes the error</param>
	public HaloReportLoadException(string message) : base(message)
	{
	}

	/// <summary>
	/// Initializes a new instance of the HaloReportLoadException class with a specified error message and inner exception
	/// </summary>
	/// <param name="message">The message that describes the error</param>
	/// <param name="innerException">The exception that is the cause of the current exception</param>
	public HaloReportLoadException(string message, Exception innerException) : base(message, innerException)
	{
	}

	/// <summary>
	/// Initializes a new instance of the HaloReportLoadException class for a report and Halo's error
	/// </summary>
	/// <param name="message">The message that describes the error</param>
	/// <param name="reportId">The ID of the report that did not load</param>
	/// <param name="loadError">Halo's <c>load_error</c> message, if any</param>
	public HaloReportLoadException(string message, int reportId, string? loadError) : base(message)
	{
		ReportId = reportId;
		LoadError = loadError;
	}
}
