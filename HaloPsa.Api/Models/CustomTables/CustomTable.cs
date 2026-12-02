using HaloPsa.Api.Models.CustomFields;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HaloPsa.Api.Models.CustomTables;

/// <summary>
/// A custom table in Halo
/// </summary>
/// <remarks>
/// The fields modelled are those the Halo specification gives the <c>CustomTable</c> schema. The specification
/// gives the table no property holding its data rows, so whatever Halo returns for them is kept, with every other
/// unmodelled field, in <see cref="AdditionalProperties"/>.
/// </remarks>
public record CustomTable
{
	/// <summary>
	/// The table's ID
	/// </summary>
	[JsonPropertyName("id")]
	public int Id { get; init; }

	/// <summary>
	/// The table's name
	/// </summary>
	[JsonPropertyName("name")]
	public string? Name { get; init; }

	/// <summary>
	/// The table's unique identifier
	/// </summary>
	[JsonPropertyName("guid")]
	public Guid? UniqueId { get; init; }

	/// <summary>
	/// The table's note
	/// </summary>
	[JsonPropertyName("note")]
	public string? Note { get; init; }

	/// <summary>
	/// The table's name in Halo's database
	/// </summary>
	[JsonPropertyName("db_name")]
	public string? DbName { get; init; }

	/// <summary>
	/// The number of records Halo reported for the table
	/// </summary>
	[JsonPropertyName("record_count")]
	public int? RecordCount { get; init; }

	/// <summary>
	/// The table's fields (columns); returned by a read by ID with <c>includedetails</c>
	/// </summary>
	[JsonPropertyName("fields")]
	public IReadOnlyList<CustomTableField>? Fields { get; init; }

	/// <summary>
	/// The table's custom fields
	/// </summary>
	[JsonPropertyName("customfields")]
	public IReadOnlyList<CustomFieldValue>? CustomFields { get; init; }

	/// <summary>
	/// Every field Halo returned that this record does not model
	/// </summary>
	[JsonExtensionData]
	public Dictionary<string, JsonElement>? AdditionalProperties { get; init; }
}
