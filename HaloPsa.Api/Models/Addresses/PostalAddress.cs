using HaloPsa.Api.Converters;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HaloPsa.Api.Models.Addresses;

/// <summary>
/// A postal address held by Halo (its <c>AddressStore</c>), as carried by a site's delivery and invoice addresses and a
/// client's main site addresses
/// </summary>
/// <remarks>
/// Modelled from Halo's API specification. Every other field Halo returns is kept in <see cref="AdditionalProperties"/>.
/// </remarks>
public record PostalAddress
{
	/// <summary>
	/// The address's ID
	/// </summary>
	[JsonPropertyName("id")]
	[JsonConverter(typeof(FlexibleNullableInt32Converter))]
	public int? Id { get; init; }

	/// <summary>
	/// The first line of the address
	/// </summary>
	[JsonPropertyName("line1")]
	public string? Line1 { get; init; }

	/// <summary>
	/// The second line of the address
	/// </summary>
	[JsonPropertyName("line2")]
	public string? Line2 { get; init; }

	/// <summary>
	/// The third line of the address
	/// </summary>
	[JsonPropertyName("line3")]
	public string? Line3 { get; init; }

	/// <summary>
	/// The fourth line of the address
	/// </summary>
	[JsonPropertyName("line4")]
	public string? Line4 { get; init; }

	/// <summary>
	/// The postcode
	/// </summary>
	[JsonPropertyName("postcode")]
	public string? Postcode { get; init; }

	/// <summary>
	/// The ID of the site the address belongs to
	/// </summary>
	[JsonPropertyName("site_id")]
	[JsonConverter(typeof(FlexibleNullableInt32Converter))]
	public int? SiteId { get; init; }

	/// <summary>
	/// Every field Halo returned that this record does not model
	/// </summary>
	[JsonExtensionData]
	public Dictionary<string, JsonElement>? AdditionalProperties { get; init; }
}
