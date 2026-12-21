using System.Text.Json;
using System.Text.Json.Serialization;

namespace HaloPsa.Api.Converters;

/// <summary>
/// Reads a JSON number into a nullable <see cref="int"/> as <see cref="FlexibleInt32Converter"/> does, so a decimal such as
/// <c>21.0</c> or a numeric string does not fail the whole response; JSON <c>null</c> stays null.
/// </summary>
public sealed class FlexibleNullableInt32Converter : JsonConverter<int?>
{
	private static readonly FlexibleInt32Converter _inner = new();

	/// <inheritdoc />
	public override int? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		ArgumentNullException.ThrowIfNull(typeToConvert);
		return reader.TokenType == JsonTokenType.Null ? null : _inner.Read(ref reader, typeof(int), options);
	}

	/// <inheritdoc />
	public override void Write(Utf8JsonWriter writer, int? value, JsonSerializerOptions options)
	{
		ArgumentNullException.ThrowIfNull(writer);
		ArgumentNullException.ThrowIfNull(options);
		if (value is { } number)
		{
			writer.WriteNumberValue(number);
		}
		else
		{
			writer.WriteNullValue();
		}
	}
}
