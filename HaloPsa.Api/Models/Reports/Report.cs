using System.Text.Json;
using System.Text.Json.Serialization;

namespace HaloPsa.Api.Models.Reports;

/// <summary>
/// A saved Halo report, as returned by <c>GET /api/Report/{id}</c>
/// </summary>
public record Report
{
	/// <summary>
	/// The report's ID
	/// </summary>
	[JsonPropertyName("id")]
	public int Id { get; init; }

	/// <summary>
	/// The report's name
	/// </summary>
	[JsonPropertyName("name")]
	public string? Name { get; init; }

	/// <summary>
	/// The report's description
	/// </summary>
	[JsonPropertyName("description")]
	public string? Description { get; init; }

	/// <summary>
	/// The result of running the report; present when it was requested with <c>loadreport=true</c>
	/// </summary>
	[JsonPropertyName("report")]
	public ReportContent? Content { get; init; }

	/// <summary>
	/// Halo's warning about the run, when it gives one (<c>_warning</c>)
	/// </summary>
	[JsonPropertyName("_warning")]
	public string? Warning { get; init; }

	/// <summary>
	/// Every field Halo returned that this record does not model
	/// </summary>
	[JsonExtensionData]
	public Dictionary<string, JsonElement>? AdditionalProperties { get; init; }
}
