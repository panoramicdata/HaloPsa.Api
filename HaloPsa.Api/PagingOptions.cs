namespace HaloPsa.Api;

/// <summary>
/// The limits every paged <c>GetAllAsync</c> reads a list under
/// </summary>
public sealed record PagingOptions
{
	/// <summary>
	/// The default limits: pages of 100, at most 1000 pages, and 3 attempts
	/// </summary>
	public static PagingOptions Default { get; } = new();

	/// <summary>
	/// The page size requested when the filter does not set one. Default is 100
	/// </summary>
	public int DefaultPageSize
	{
		get;
		init => field = Positive(value, nameof(DefaultPageSize));
	} = 100;

	/// <summary>
	/// The most pages read in one pass before giving up. Default is 1000
	/// </summary>
	/// <remarks>
	/// A backstop for an endpoint that does not honour the paging parameters; a page holding only records already
	/// received is caught without waiting for it.
	/// </remarks>
	public int MaxPages
	{
		get;
		init => field = Positive(value, nameof(MaxPages));
	} = 1000;

	/// <summary>
	/// How many times the listing is started again because Halo's reported total moved part-way through. Default is 3
	/// </summary>
	public int MaxAttempts
	{
		get;
		init => field = Positive(value, nameof(MaxAttempts));
	} = 3;

	private static int Positive(int value, string name)
		=> value > 0 ? value : throw new ArgumentOutOfRangeException(name, value, $"{name} must be greater than zero.");
}