using System.Text.Json;
using System.Text.Json.Serialization;

namespace HaloPsa.Api.Models.Agents;

/// <summary>
/// An agent (a Halo technician user, Halo's <c>Uname</c>)
/// </summary>
/// <remarks>
/// Only the core fields are modelled; every other field Halo returns, including the many a read by id adds, is kept in
/// <see cref="AdditionalProperties"/>.
/// </remarks>
public record Agent
{
	/// <summary>
	/// The agent's ID
	/// </summary>
	[JsonPropertyName("id")]
	public int Id { get; init; }

	/// <summary>
	/// The agent's display name
	/// </summary>
	[JsonPropertyName("name")]
	public string Name { get; init; } = string.Empty;

	/// <summary>
	/// The agent's first name
	/// </summary>
	[JsonPropertyName("firstname")]
	public string? FirstName { get; init; }

	/// <summary>
	/// The agent's surname
	/// </summary>
	[JsonPropertyName("surname")]
	public string? Surname { get; init; }

	/// <summary>
	/// The agent's initials
	/// </summary>
	[JsonPropertyName("initials")]
	public string? Initials { get; init; }

	/// <summary>
	/// The agent's email address
	/// </summary>
	/// <remarks>
	/// Halo may leave the field out; it was absent from the agent read when this was checked.
	/// </remarks>
	[JsonPropertyName("email")]
	public string? EmailAddress { get; init; }

	/// <summary>
	/// The agent's job title
	/// </summary>
	[JsonPropertyName("jobtitle")]
	public string? JobTitle { get; init; }

	/// <summary>
	/// The name of the agent's default team
	/// </summary>
	[JsonPropertyName("team")]
	public string? Team { get; init; }

	/// <summary>
	/// Whether the agent is disabled
	/// </summary>
	[JsonPropertyName("isdisabled")]
	public bool IsDisabled { get; init; }

	/// <summary>
	/// The agent ID of the agent's line manager; 0 when there is none
	/// </summary>
	[JsonPropertyName("linemanager")]
	public int? LineManagerId { get; init; }

	/// <summary>
	/// Every field Halo returned that this record does not model
	/// </summary>
	[JsonExtensionData]
	public Dictionary<string, JsonElement>? AdditionalProperties { get; init; }
}
