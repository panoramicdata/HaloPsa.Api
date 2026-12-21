using HaloPsa.Api.Converters;
using HaloPsa.Api.Models.Addresses;
using HaloPsa.Api.Models.CustomFields;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HaloPsa.Api.Models.Sites;

/// <summary>
/// Represents a client site in the Halo system
/// </summary>
public record Site
{
	/// <summary>
	/// The unique identifier for the site
	/// </summary>
	[JsonPropertyName("id")]
	public int Id { get; init; }

	/// <summary>
	/// The name of the site
	/// </summary>
	[JsonPropertyName("name")]
	public string Name { get; init; } = string.Empty;

	/// <summary>
	/// The description of the site
	/// </summary>
	[JsonPropertyName("description")]
	public string? Description { get; init; }

	/// <summary>
	/// The client ID this site belongs to
	/// </summary>
	/// <remarks>
	/// Halo serialises this as a decimal (<c>21.0</c>), so it needs <see cref="FlexibleInt32Converter"/>
	/// rather than the default int handling, which rejects it and fails the whole response.
	/// </remarks>
	[JsonPropertyName("client_id")]
	[JsonConverter(typeof(FlexibleInt32Converter))]
	public int ClientId { get; init; }

	/// <summary>
	/// The client name this site belongs to
	/// </summary>
	[JsonPropertyName("client_name")]
	public string? ClientName { get; init; }

	/// <summary>
	/// Whether this site is active
	/// </summary>
	[JsonPropertyName("inactive")]
	public bool IsInactive { get; init; }

	/// <summary>
	/// The primary phone number for the site
	/// </summary>
	[JsonPropertyName("phonenumber")]
	public string? PhoneNumber { get; init; }

	/// <summary>
	/// The mobile phone number for the site
	/// </summary>
	[JsonPropertyName("mobilenumber")]
	public string? MobileNumber { get; init; }

	/// <summary>
	/// The email address for the site
	/// </summary>
	[JsonPropertyName("emailaddress")]
	public string? EmailAddress { get; init; }

	/// <summary>
	/// The website URL for the site
	/// </summary>
	[JsonPropertyName("website")]
	public string? Website { get; init; }

	/// <summary>
	/// The full address of the site
	/// </summary>
	/// <remarks>Not a field of Halo's Site record in its API specification, and not confirmed against a live Halo. The specification's address fields are <see cref="DeliveryAddress"/> and <see cref="DeliveryAddressLine1"/> to <see cref="DeliveryAddressLine5"/>.</remarks>
	[JsonPropertyName("address")]
	public string? Address { get; init; }

	/// <summary>
	/// The first line of the address
	/// </summary>
	/// <remarks>Not a field of Halo's Site record in its API specification, and not confirmed against a live Halo. The specification's address fields are <see cref="DeliveryAddress"/> and <see cref="DeliveryAddressLine1"/> to <see cref="DeliveryAddressLine5"/>.</remarks>
	[JsonPropertyName("addressline1")]
	public string? AddressLine1 { get; init; }

	/// <summary>
	/// The second line of the address
	/// </summary>
	/// <remarks>Not a field of Halo's Site record in its API specification, and not confirmed against a live Halo. The specification's address fields are <see cref="DeliveryAddress"/> and <see cref="DeliveryAddressLine1"/> to <see cref="DeliveryAddressLine5"/>.</remarks>
	[JsonPropertyName("addressline2")]
	public string? AddressLine2 { get; init; }

	/// <summary>
	/// The city of the site
	/// </summary>
	/// <remarks>Not a field of Halo's Site record in its API specification, and not confirmed against a live Halo. The specification's address fields are <see cref="DeliveryAddress"/> and <see cref="DeliveryAddressLine1"/> to <see cref="DeliveryAddressLine5"/>.</remarks>
	[JsonPropertyName("city")]
	public string? City { get; init; }

	/// <summary>
	/// The state or county of the site
	/// </summary>
	/// <remarks>Not a field of Halo's Site record in its API specification, and not confirmed against a live Halo. The specification's address fields are <see cref="DeliveryAddress"/> and <see cref="DeliveryAddressLine1"/> to <see cref="DeliveryAddressLine5"/>.</remarks>
	[JsonPropertyName("county")]
	public string? County { get; init; }

	/// <summary>
	/// The postal code of the site
	/// </summary>
	/// <remarks>Not a field of Halo's Site record in its API specification, and not confirmed against a live Halo. The specification's address fields are <see cref="DeliveryAddress"/> and <see cref="DeliveryAddressLine1"/> to <see cref="DeliveryAddressLine5"/>.</remarks>
	[JsonPropertyName("postcode")]
	public string? PostCode { get; init; }

	/// <summary>
	/// The country of the site
	/// </summary>
	/// <remarks>Not a field of Halo's Site record in its API specification, and not confirmed against a live Halo. The specification's address fields are <see cref="DeliveryAddress"/> and <see cref="DeliveryAddressLine1"/> to <see cref="DeliveryAddressLine5"/>.</remarks>
	[JsonPropertyName("country")]
	public string? Country { get; init; }

	/// <summary>
	/// Notes about the site
	/// </summary>
	[JsonPropertyName("notes")]
	public string? Notes { get; init; }

	/// <summary>
	/// Whether this is the main site for the client
	/// </summary>
	/// <remarks>Not a field of Halo's Site record in its API specification, and not confirmed against a live Halo. The specification marks the main site with <see cref="Clients.Client.MainSiteId"/>.</remarks>
	[JsonPropertyName("ismainsite")]
	public bool IsMainSite { get; init; }

	/// <summary>
	/// The custom field values on this site
	/// </summary>
	/// <remarks>
	/// Halo only returns custom fields that were asked for, via <see cref="SiteFilter.IncludeCustomFields"/>.
	/// </remarks>
	[JsonPropertyName("customfields")]
	public IReadOnlyList<CustomFieldValue>? CustomFields { get; init; }

	/// <summary>
	/// The site's delivery address, with its postcode
	/// </summary>
	/// <remarks>
	/// Halo's specification gives it on a site read by id; a list read gives the flattened
	/// <see cref="DeliveryAddressLine1"/> to <see cref="DeliveryAddressLine5"/> instead.
	/// </remarks>
	[JsonPropertyName("delivery_address")]
	public PostalAddress? DeliveryAddress { get; init; }

	/// <summary>
	/// The first line of the delivery address
	/// </summary>
	[JsonPropertyName("delivery_address_line1")]
	public string? DeliveryAddressLine1 { get; init; }

	/// <summary>
	/// The second line of the delivery address
	/// </summary>
	[JsonPropertyName("delivery_address_line2")]
	public string? DeliveryAddressLine2 { get; init; }

	/// <summary>
	/// The third line of the delivery address
	/// </summary>
	[JsonPropertyName("delivery_address_line3")]
	public string? DeliveryAddressLine3 { get; init; }

	/// <summary>
	/// The fourth line of the delivery address
	/// </summary>
	[JsonPropertyName("delivery_address_line4")]
	public string? DeliveryAddressLine4 { get; init; }

	/// <summary>
	/// The fifth line of the delivery address
	/// </summary>
	/// <remarks>
	/// Halo's specification does not say what this line holds; the postcode is certain only on <see cref="DeliveryAddress"/>.
	/// </remarks>
	[JsonPropertyName("delivery_address_line5")]
	public string? DeliveryAddressLine5 { get; init; }

	/// <summary>
	/// The site's invoice address, with its postcode
	/// </summary>
	[JsonPropertyName("invoice_address")]
	public PostalAddress? InvoiceAddress { get; init; }

	/// <summary>
	/// Whether the invoice address is the delivery address
	/// </summary>
	[JsonPropertyName("invoice_address_isdelivery")]
	public bool? InvoiceAddressIsDelivery { get; init; }

	/// <summary>
	/// The ID of the site's main contact
	/// </summary>
	[JsonPropertyName("maincontact_id")]
	[JsonConverter(typeof(FlexibleNullableInt32Converter))]
	public int? MainContactId { get; init; }

	/// <summary>
	/// The name of the site's main contact
	/// </summary>
	[JsonPropertyName("maincontact_name")]
	public string? MainContactName { get; init; }

	/// <summary>
	/// Every field Halo returned that this record does not model
	/// </summary>
	[JsonExtensionData]
	public Dictionary<string, JsonElement>? AdditionalProperties { get; init; }
}