using HaloPsa.Api.Converters;
using HaloPsa.Api.Models.Addresses;
using HaloPsa.Api.Models.CustomFields;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HaloPsa.Api.Models.Clients;

/// <summary>
/// Represents a client entity in the Halo system
/// </summary>
public record Client
{
	/// <summary>
	/// The unique identifier for the client
	/// </summary>
	[JsonPropertyName("id")]
	public int Id { get; init; }

	/// <summary>
	/// The name of the client
	/// </summary>
	[JsonPropertyName("name")]
	public string Name { get; init; } = string.Empty;

	/// <summary>
	/// Whether the client is active
	/// </summary>
	[JsonPropertyName("inactive")]
	public bool IsInactive { get; init; }

	/// <summary>
	/// The client's top-level status
	/// </summary>
	[JsonPropertyName("toplevel_id")]
	public int? TopLevelId { get; init; }

	/// <summary>
	/// The client's website URL
	/// </summary>
	[JsonPropertyName("website")]
	public string? Website { get; init; }

	/// <summary>
	/// The client's notes
	/// </summary>
	[JsonPropertyName("notes")]
	public string? Notes { get; init; }

	/// <summary>
	/// The custom field values on this client
	/// </summary>
	/// <remarks>
	/// A list read returns only the custom fields asked for with <see cref="ClientFilter.IncludeCustomFields"/>; a read by id returns them when <c>includeDetails</c> is true.
	/// </remarks>
	[JsonPropertyName("customfields")]
	public IReadOnlyList<CustomFieldValue>? CustomFields { get; init; }

	/// <summary>
	/// The ID of the client's main site
	/// </summary>
	/// <remarks>
	/// Halo marks the main site on the client, not on the site: a site is the main site when its id equals this.
	/// </remarks>
	[JsonPropertyName("main_site_id")]
	[JsonConverter(typeof(FlexibleNullableInt32Converter))]
	public int? MainSiteId { get; init; }

	/// <summary>
	/// The name of the client's main site
	/// </summary>
	[JsonPropertyName("main_site_name")]
	public string? MainSiteName { get; init; }

	/// <summary>
	/// The delivery address of the client's main site
	/// </summary>
	/// <remarks>
	/// Halo holds addresses on sites; a client has no address of its own. Halo's specification lists this on a client
	/// read by id, not on a list read.
	/// </remarks>
	[JsonPropertyName("main_delivery_address")]
	public PostalAddress? MainDeliveryAddress { get; init; }

	/// <summary>
	/// The invoice address of the client's main site
	/// </summary>
	/// <remarks>
	/// Halo's specification lists this on a client read by id, not on a list read.
	/// </remarks>
	[JsonPropertyName("main_invoice_address")]
	public PostalAddress? MainInvoiceAddress { get; init; }

	/// <summary>
	/// The agent ID of the client's account manager (Halo's <c>accountmanagertech</c>)
	/// </summary>
	/// <remarks>
	/// Read the agent with <c>Psa.Agents.GetByIdAsync</c>. Halo uses a value below 1 for none.
	/// </remarks>
	[JsonPropertyName("accountmanagertech")]
	[JsonConverter(typeof(FlexibleNullableInt32Converter))]
	public int? AccountManagerAgentId { get; init; }

	/// <summary>
	/// The name of the client's account manager
	/// </summary>
	/// <remarks>
	/// Halo's specification lists this on a client read by id, not on a list read.
	/// </remarks>
	[JsonPropertyName("accountmanagertech_name")]
	public string? AccountManagerName { get; init; }

	/// <summary>
	/// The email address of the client's account manager
	/// </summary>
	/// <remarks>
	/// Halo's specification lists this on a client read by id, not on a list read.
	/// </remarks>
	[JsonPropertyName("accountmanagertech_email")]
	public string? AccountManagerEmailAddress { get; init; }

	/// <summary>
	/// Every field Halo returned that this record does not model
	/// </summary>
	[JsonExtensionData]
	public Dictionary<string, JsonElement>? AdditionalProperties { get; init; }
}