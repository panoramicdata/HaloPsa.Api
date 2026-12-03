using System.Text.Json;
using System.Text.Json.Serialization;

namespace HaloPsa.Api.Models.ClientContracts;

/// <summary>
/// Response wrapper for client contract list operations
/// </summary>
/// <remarks>
/// The Halo specification gives this response no schema. It is read whether Halo returns the contracts as a plain
/// array or wrapped under <c>contracts</c>.
/// </remarks>
[JsonConverter(typeof(ClientContractsResponseConverter))]
public record ClientContractsResponse : IListResponse<ClientContract>
{
	/// <inheritdoc />
	IReadOnlyList<ClientContract> IListResponse<ClientContract>.Items => Contracts;

	/// <summary>
	/// The list of contracts
	/// </summary>
	[JsonPropertyName("contracts")]
	public IReadOnlyList<ClientContract> Contracts { get; init; } = [];

	/// <summary>
	/// The number of contracts Halo reported, or 0 when it reported none
	/// </summary>
	/// <remarks>
	/// It is 0, not the number of contracts returned, when Halo sends no <c>record_count</c>: a paged read checks
	/// every page against the first page's total, so standing in the page's own size would make a short last page
	/// look like a total that moved.
	/// </remarks>
	[JsonPropertyName("record_count")]
	public int RecordCount { get; init; }
}

internal sealed class ClientContractsResponseConverter : JsonConverter<ClientContractsResponse>
{
	private const string ItemsPropertyName = "contracts";

	public override ClientContractsResponse Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		if (reader.TokenType == JsonTokenType.StartArray)
		{
			return new() { Contracts = JsonSerializer.Deserialize<List<ClientContract>>(ref reader, options) ?? [] };
		}

		if (reader.TokenType != JsonTokenType.StartObject)
		{
			throw new JsonException($"Expected an array or an object for {nameof(ClientContractsResponse)}, but found {reader.TokenType}.");
		}

		using var document = JsonDocument.ParseValue(ref reader);
		var root = document.RootElement;

		return new()
		{
			Contracts = root.TryGetProperty(ItemsPropertyName, out var items)
				? items.Deserialize<List<ClientContract>>(options) ?? []
				: [],
			RecordCount = root.TryGetProperty("record_count", out var count) && count.TryGetInt32(out var recordCount)
				? recordCount
				: 0
		};
	}

	public override void Write(Utf8JsonWriter writer, ClientContractsResponse value, JsonSerializerOptions options)
	{
		writer.WriteStartObject();
		writer.WritePropertyName(ItemsPropertyName);
		JsonSerializer.Serialize(writer, value.Contracts, options);
		writer.WriteNumber("record_count", value.RecordCount);
		writer.WriteEndObject();
	}
}
