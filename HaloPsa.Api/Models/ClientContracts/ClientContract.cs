using System.Text.Json;
using System.Text.Json.Serialization;

namespace HaloPsa.Api.Models.ClientContracts;

/// <summary>
/// A client contract in Halo (Halo's <c>ContractHeader</c>)
/// </summary>
/// <remarks>
/// Only the core fields are modelled; every other field Halo returns, including the contract detail a read by id
/// with <c>includedetails</c> adds, is kept in <see cref="AdditionalProperties"/>.
/// </remarks>
public record ClientContract
{
	/// <summary>
	/// The contract's ID
	/// </summary>
	[JsonPropertyName("id")]
	public int Id { get; init; }

	/// <summary>
	/// The contract reference
	/// </summary>
	[JsonPropertyName("ref")]
	public string? Ref { get; init; }

	/// <summary>
	/// The contract's additional reference
	/// </summary>
	[JsonPropertyName("refextra")]
	public string? RefExtra { get; init; }

	/// <summary>
	/// The ID of the client the contract belongs to
	/// </summary>
	[JsonPropertyName("client_id")]
	public int? ClientId { get; init; }

	/// <summary>
	/// The name of the client the contract belongs to
	/// </summary>
	[JsonPropertyName("client_name")]
	public string? ClientName { get; init; }

	/// <summary>
	/// The ID of the site the contract applies to
	/// </summary>
	[JsonPropertyName("site_id")]
	public int? SiteId { get; init; }

	/// <summary>
	/// The name of the site the contract applies to
	/// </summary>
	[JsonPropertyName("site_name")]
	public string? SiteName { get; init; }

	/// <summary>
	/// The date the contract starts
	/// </summary>
	[JsonPropertyName("start_date")]
	public DateTime? StartDate { get; init; }

	/// <summary>
	/// The date the contract ends
	/// </summary>
	[JsonPropertyName("end_date")]
	public DateTime? EndDate { get; init; }

	/// <summary>
	/// The ID of the contract's type
	/// </summary>
	[JsonPropertyName("contracttype")]
	public int? ContractType { get; init; }

	/// <summary>
	/// The name of the contract's type
	/// </summary>
	[JsonPropertyName("contracttype_name")]
	public string? ContractTypeName { get; init; }

	/// <summary>
	/// The contract's status as text
	/// </summary>
	[JsonPropertyName("contract_status")]
	public string? ContractStatus { get; init; }

	/// <summary>
	/// The contract's status code
	/// </summary>
	[JsonPropertyName("status")]
	public int? Status { get; init; }

	/// <summary>
	/// Whether the contract is active
	/// </summary>
	[JsonPropertyName("active")]
	public bool? Active { get; init; }

	/// <summary>
	/// Whether the contract has expired
	/// </summary>
	[JsonPropertyName("expired")]
	public bool? Expired { get; init; }

	/// <summary>
	/// The contract's note
	/// </summary>
	[JsonPropertyName("note")]
	public string? Note { get; init; }

	/// <summary>
	/// Every field Halo returned that this record does not model
	/// </summary>
	[JsonExtensionData]
	public Dictionary<string, JsonElement>? AdditionalProperties { get; init; }
}
