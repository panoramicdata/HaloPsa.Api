using HaloPsa.Api.Converters;
using System.Text.Json.Serialization;

namespace HaloPsa.Api.Models.Agents;

/// <summary>
/// Response wrapper for agent list operations
/// </summary>
/// <remarks>
/// Halo returns the agents as a plain array to an unpaged request, and wrapped under <c>results</c> with a
/// <c>record_count</c> to a paged one. Both are read.
/// </remarks>
[JsonConverter(typeof(AgentsResponseConverter))]
public record AgentsResponse : IListResponse<Agent>
{
	/// <inheritdoc />
	IReadOnlyList<Agent> IListResponse<Agent>.Items => Agents;

	/// <summary>
	/// The list of agents
	/// </summary>
	[JsonPropertyName("results")]
	public IReadOnlyList<Agent> Agents { get; init; } = [];

	/// <summary>
	/// The number of agents Halo reported, or 0 when it reported none
	/// </summary>
	/// <remarks>
	/// On a paged request it is the total number of matching agents, and 0 on a page past the end. It is 0, not the
	/// number of agents returned, when Halo sends no <c>record_count</c>, so a paged read never mistakes a short last
	/// page for a total that moved.
	/// </remarks>
	[JsonPropertyName("record_count")]
	public int RecordCount { get; init; }
}

internal sealed class AgentsResponseConverter() : ArrayOrWrapperConverter<AgentsResponse, Agent>("results")
{
	protected override AgentsResponse Create(IReadOnlyList<Agent> items, int recordCount)
		=> new() { Agents = items, RecordCount = recordCount };

	protected override IReadOnlyList<Agent> GetItems(AgentsResponse value) => value.Agents;

	protected override int GetRecordCount(AgentsResponse value) => value.RecordCount;

	protected override bool CountsItemsWhenTotalMissing => false;
}
