using HaloPsa.Api.Converters;
using System.Text.Json.Serialization;

namespace HaloPsa.Api.Models.CustomTables;

/// <summary>
/// Response wrapper for custom table list operations
/// </summary>
/// <remarks>
/// The Halo specification gives this response no schema. It is read whether Halo returns the tables as a plain
/// array or wrapped under <c>customtables</c>.
/// </remarks>
[JsonConverter(typeof(CustomTablesResponseConverter))]
public record CustomTablesResponse : IListResponse<CustomTable>
{
	/// <inheritdoc />
	IReadOnlyList<CustomTable> IListResponse<CustomTable>.Items => CustomTables;

	/// <summary>
	/// The list of custom tables
	/// </summary>
	[JsonPropertyName("customtables")]
	public IReadOnlyList<CustomTable> CustomTables { get; init; } = [];

	/// <summary>
	/// The number of custom tables returned
	/// </summary>
	[JsonPropertyName("record_count")]
	public int RecordCount { get; init; }
}

internal sealed class CustomTablesResponseConverter() : ArrayOrWrapperConverter<CustomTablesResponse, CustomTable>("customtables")
{
	protected override CustomTablesResponse Create(IReadOnlyList<CustomTable> items, int recordCount)
		=> new() { CustomTables = items, RecordCount = recordCount };

	protected override IReadOnlyList<CustomTable> GetItems(CustomTablesResponse value) => value.CustomTables;

	protected override int GetRecordCount(CustomTablesResponse value) => value.RecordCount;
}
