using System.Text.Json;
using System.Text.Json.Serialization;

namespace HaloPsa.Api.Models.Lookups;

/// <summary>
/// One value of a Halo lookup (a "lookup code"), as returned by <c>GET /api/Lookup?lookupid=</c>
/// </summary>
/// <remarks>
/// <para>Halo returns no separate code field. Halo calls these rows lookup codes, so <see cref="Id"/> is taken as the
/// value's code. It identifies the value within its lookup only, so it is not unique across lookups, and it can be 0 or
/// negative.</para>
/// <para>The extra columns a lookup carries (<c>value2</c> to <c>value10</c>, their <c>_bool</c> forms, <c>custom1</c>
/// and <c>custom2</c>) mean something different in each lookup, so they are kept in <see cref="AdditionalProperties"/>.</para>
/// </remarks>
public record LookupValue
{
	/// <summary>
	/// The ID of the lookup this value belongs to
	/// </summary>
	[JsonPropertyName("lookupid")]
	public int LookupId { get; init; }

	/// <summary>
	/// The value's ID, its code within the lookup
	/// </summary>
	[JsonPropertyName("id")]
	public int Id { get; init; }

	/// <summary>
	/// The value's name
	/// </summary>
	[JsonPropertyName("name")]
	public string Name { get; init; } = string.Empty;

	/// <summary>
	/// Whether the value is inactive, when Halo says
	/// </summary>
	[JsonPropertyName("inactive")]
	public bool? IsInactive { get; init; }

	/// <summary>
	/// The value's position in the lookup, when Halo says
	/// </summary>
	[JsonPropertyName("sequence")]
	public int? Sequence { get; init; }

	/// <summary>
	/// Every field Halo returned that this record does not model
	/// </summary>
	[JsonExtensionData]
	public Dictionary<string, JsonElement>? AdditionalProperties { get; init; }
}
