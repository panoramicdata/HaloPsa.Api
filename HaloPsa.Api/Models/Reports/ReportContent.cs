using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace HaloPsa.Api.Models.Reports;

/// <summary>
/// The result of running a saved report: whether it loaded, Halo's error when it did not, and its rows
/// </summary>
public record ReportContent
{
	/// <summary>
	/// Whether Halo ran the report
	/// </summary>
	[JsonPropertyName("loaded")]
	public bool Loaded { get; init; }

	/// <summary>
	/// Halo's message when the report could not be run
	/// </summary>
	[JsonPropertyName("load_error")]
	public string? LoadError { get; init; }

	/// <summary>
	/// The report's rows, one JSON object per row keyed by the report's own column names
	/// </summary>
	[JsonPropertyName("rows")]
	public IReadOnlyList<JsonObject> Rows { get; init; } = [];

	/// <summary>
	/// Every field Halo returned that this record does not model
	/// </summary>
	[JsonExtensionData]
	public Dictionary<string, JsonElement>? AdditionalProperties { get; init; }
}
