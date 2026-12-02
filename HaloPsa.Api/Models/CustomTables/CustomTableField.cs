using System.Text.Json;
using System.Text.Json.Serialization;

namespace HaloPsa.Api.Models.CustomTables;

/// <summary>
/// A field (column) of a custom table (Halo's <c>FieldInfo</c>)
/// </summary>
public record CustomTableField
{
	/// <summary>
	/// The field's ID
	/// </summary>
	[JsonPropertyName("id")]
	public int Id { get; init; }

	/// <summary>
	/// The field's internal name
	/// </summary>
	[JsonPropertyName("name")]
	public string? Name { get; init; }

	/// <summary>
	/// The label shown to users for the field
	/// </summary>
	[JsonPropertyName("label")]
	public string? Label { get; init; }

	/// <summary>
	/// The field's type code
	/// </summary>
	[JsonPropertyName("type")]
	public int? Type { get; init; }

	/// <summary>
	/// The field's input type code
	/// </summary>
	[JsonPropertyName("inputtype")]
	public int? InputType { get; init; }

	/// <summary>
	/// The rows of the table this field looks up, when it is a table field
	/// </summary>
	[JsonPropertyName("table_values")]
	public IReadOnlyList<CustomTableRow>? TableValues { get; init; }

	/// <summary>
	/// Every field Halo returned that this record does not model
	/// </summary>
	[JsonExtensionData]
	public Dictionary<string, JsonElement>? AdditionalProperties { get; init; }
}
