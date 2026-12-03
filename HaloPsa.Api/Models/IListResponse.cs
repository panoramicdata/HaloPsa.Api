namespace HaloPsa.Api.Models;

/// <summary>
/// A Halo list response: the items it carries and the record count Halo reported
/// </summary>
/// <typeparam name="TItem">The item type</typeparam>
public interface IListResponse<out TItem>
{
	/// <summary>
	/// The items in this response
	/// </summary>
	IReadOnlyList<TItem> Items { get; }

	/// <summary>
	/// Halo's <c>record_count</c>: the total number of matching records on a paged request
	/// </summary>
	int RecordCount { get; }
}