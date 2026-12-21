using System.Text.Json;
using System.Text.Json.Serialization;

namespace HaloPsa.Api.Models.Feedback;

/// <summary>
/// One customer satisfaction survey response (Halo's <c>Feedback</c>), as returned by <c>GET /api/Feedback</c>
/// </summary>
/// <remarks>
/// Halo's feedback record carries the ticket, not the client: read the ticket to find its client. Every other field
/// Halo returns is kept in <see cref="AdditionalProperties"/>.
/// </remarks>
public record FeedbackEntry
{
	/// <summary>
	/// The feedback's ID
	/// </summary>
	[JsonPropertyName("id")]
	public int Id { get; init; }

	/// <summary>
	/// The ID of the ticket the feedback is about
	/// </summary>
	[JsonPropertyName("ticket_id")]
	public int TicketId { get; init; }

	/// <summary>
	/// The score given
	/// </summary>
	/// <remarks>
	/// What each value means is configured in Halo; it is passed through as given.
	/// </remarks>
	[JsonPropertyName("score")]
	public int Score { get; init; }

	/// <summary>
	/// Halo's score band for the score
	/// </summary>
	[JsonPropertyName("score_band")]
	public int? ScoreBand { get; init; }

	/// <summary>
	/// When the feedback was given, as Halo sends it, with no time zone
	/// </summary>
	[JsonPropertyName("date")]
	public DateTime? Date { get; init; }

	/// <summary>
	/// The comment left with the score
	/// </summary>
	[JsonPropertyName("comment")]
	public string? Comment { get; init; }

	/// <summary>
	/// Halo's <c>feedback_faultid</c>; 0 when not set
	/// </summary>
	/// <remarks>
	/// Halo's specification does not say what it holds; by its name, a ticket raised from the feedback.
	/// </remarks>
	[JsonPropertyName("feedback_faultid")]
	public int? FeedbackTicketId { get; init; }

	/// <summary>
	/// Every field Halo returned that this record does not model
	/// </summary>
	[JsonExtensionData]
	public Dictionary<string, JsonElement>? AdditionalProperties { get; init; }
}
