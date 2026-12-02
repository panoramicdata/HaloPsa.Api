using HaloPsa.Api.Models.CustomFields;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HaloPsa.Api.Models.CustomTables;

/// <summary>
/// A row of a custom table (Halo's <c>CustomTableRow</c>)
/// </summary>
public record CustomTableRow
{
	/// <summary>
	/// The row's ID
	/// </summary>
	[JsonPropertyName("id")]
	public int Id { get; init; }

	/// <summary>
	/// The ID of the record the row belongs to
	/// </summary>
	[JsonPropertyName("fkid")]
	public int? ForeignKeyId { get; init; }

	/// <summary>
	/// The row's display text
	/// </summary>
	[JsonPropertyName("display")]
	public string? Display { get; init; }

	/// <summary>
	/// The row's column values
	/// </summary>
	[JsonPropertyName("customfields")]
	public IReadOnlyList<CustomFieldValue>? CustomFields { get; init; }

	/// <summary>
	/// Every field Halo returned that this record does not model
	/// </summary>
	[JsonExtensionData]
	public Dictionary<string, JsonElement>? AdditionalProperties { get; init; }
}
