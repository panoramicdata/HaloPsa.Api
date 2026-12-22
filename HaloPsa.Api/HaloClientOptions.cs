using HaloPsa.Api.RateLimiting;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;

namespace HaloPsa.Api;

/// <summary>
/// Configuration options for the Halo API client
/// </summary>
public class HaloClientOptions
{
	private static readonly Regex _guidRegex = new(
		@"^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$",
		RegexOptions.Compiled);

	/// <summary>
	/// Gets or sets the Halo account identifier
	/// </summary>
	public required string Account { get; init; }

	/// <summary>
	/// Gets or sets the Halo client ID (must be in GUID format)
	/// </summary>
	public required string ClientId { get; init; }

	/// <summary>
	/// Gets or sets the Halo client secret
	/// </summary>
	public required string ClientSecret { get; init; }

	/// <summary>
	/// Gets or sets the HTTP request timeout; when <see cref="RateLimiter"/> is set it applies to each attempt and starts once the attempt's slot is acquired. Default is 30 seconds
	/// </summary>
	/// <remarks>
	/// Without a <see cref="RateLimiter"/> it bounds the whole call, every retry and every wait between them included, so the waits a 429's
	/// Retry-After asks for count against it: allow for <see cref="MaxRetryAttempts"/> times <see cref="MaxRetryDelay"/>.
	/// </remarks>
	public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromSeconds(30);

	/// <summary>
	/// Gets or sets the maximum number of retry attempts for failed requests; a POST is never retried, except on a 429 Too Many Requests when no <see cref="RateLimiter"/> is set; with one set, a 429 is never retried. Default is 3
	/// </summary>
	public int MaxRetryAttempts { get; init; } = 3;

	/// <summary>
	/// Gets or sets the initial delay between retry attempts. Default is 1 second
	/// </summary>
	public TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(1);

	/// <summary>
	/// Gets or sets the logger instance for HTTP operations. If null, no logging is performed
	/// </summary>
	public ILogger? Logger { get; init; }

	/// <summary>
	/// Gets or sets whether to log HTTP requests
	/// </summary>
	public bool EnableRequestLogging { get; init; }

	/// <summary>
	/// Gets or sets whether to log HTTP responses
	/// </summary>
	public bool EnableResponseLogging { get; init; }

	/// <summary>
	/// Gets or sets additional default headers to include with all requests
	/// </summary>
	public IReadOnlyDictionary<string, string> DefaultHeaders { get; init; } = new Dictionary<string, string>();

	/// <summary>
	/// The User-Agent sent with every request, the token request included. Null or blank sends Halo.Api/.NET.
	/// </summary>
	public string? UserAgent { get; init; }

	internal const string DefaultUserAgent = "Halo.Api/.NET";

	internal string EffectiveUserAgent => string.IsNullOrWhiteSpace(UserAgent) ? DefaultUserAgent : UserAgent;

	/// <summary>
	/// Gets or sets whether to use exponential back-off for retries. Default is true
	/// </summary>
	public bool UseExponentialBackoff { get; init; } = true;

	/// <summary>
	/// Gets or sets the longest wait before a retry: it caps the exponential back-off and the wait a 429's Retry-After asks for. Default is 30 seconds
	/// </summary>
	/// <remarks>
	/// Without a <see cref="RateLimiter"/>, a retried 429 waits for its Retry-After (delta-seconds or an HTTP date) instead of the back-off, up to this value;
	/// a 429 with no Retry-After, and every other retried status, keeps the back-off.
	/// </remarks>
	public TimeSpan MaxRetryDelay { get; init; } = TimeSpan.FromSeconds(30);

	/// <summary>
	/// Gets or sets whether the client refuses every request that could change the server, before it is sent. Default is false
	/// </summary>
	public bool IsReadOnly { get; set; }

	/// <summary>
	/// Gets or sets whether this client is restricted to reads. Superseded by <see cref="IsReadOnly"/>.
	/// </summary>
	[Obsolete("Use IsReadOnly")]
	public bool ReadOnly
	{
		get => IsReadOnly;
		set => IsReadOnly = value;
	}

	/// <summary>
	/// Gets the full base URL of the Halo instance, overriding the default
	/// <c>https://{Account}.halopsa.com</c>.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Leave this <see langword="null"/> - the default - for a Halo-hosted PSA tenant, where the account name
	/// and the <c>halopsa.com</c> domain are enough to reach the instance.
	/// </para>
	/// <para>
	/// Set it when the instance is not at that address. Two cases in practice: an ITSM-branded tenant, which
	/// Halo hosts at <c>https://{account}.haloitsm.com</c>, and a self-hosted instance at an arbitrary
	/// hostname. Without this, neither is reachable at all - the default is not a convention that can be worked
	/// around by choosing a different account name.
	/// </para>
	/// <para>
	/// Give the scheme and host only, with no trailing path: the API paths already carry their own <c>/api</c>
	/// prefix and authentication posts to <c>/auth/token</c>, both relative to this. A trailing slash is
	/// accepted and trimmed.
	/// </para>
	/// <example>
	/// <code>
	/// var options = new HaloClientOptions
	/// {
	///     Account = "contosoitsm",
	///     BaseUrl = "https://contosoitsm.haloitsm.com",
	///     ClientId = clientId,
	///     ClientSecret = clientSecret
	/// };
	/// </code>
	/// </example>
	/// </remarks>
	public string? BaseUrl { get; init; }

	/// <summary>
	/// Gets the limits every paged <c>GetAllAsync</c> reads a list under. Default is <see cref="PagingOptions.Default"/>
	/// </summary>
	public PagingOptions Paging { get; init; } = PagingOptions.Default;

	/// <summary>
	/// Gets the row count at which a report run is treated as cut short. Default is
	/// <see cref="Infrastructure.ReportsApiWrapper.DefaultRowCap"/> (50,000)
	/// </summary>
	/// <remarks>
	/// Halo's API documents no paging for report runs and reports no total, so a run returning this many rows or more throws
	/// <see cref="Exceptions.HaloReportTruncatedException"/> rather than return a result that may be missing rows.
	/// </remarks>
	public int ReportRowCap
	{
		get;
		init => field = value > 0
			? value
			: throw new ArgumentOutOfRangeException(nameof(ReportRowCap), value, $"{nameof(ReportRowCap)} must be greater than zero.");
	} = Infrastructure.ReportsApiWrapper.DefaultRowCap;

	/// <summary>
	/// Gets or sets the rate limiter that paces every attempt sent to Halo, including retries, the re-send after a 401 and the token request.
	/// </summary>
	/// <remarks>
	/// <see cref="RequestTimeout"/> then applies to each attempt and starts once its slot is acquired; there is no overall timeout for a call, so pass a
	/// <see cref="CancellationToken"/> to bound it. See <see cref="IRateLimiter"/> for what the limiter is called with and when.
	/// A limiter gives up by throwing <see cref="Exceptions.HaloRequestNotSentException"/>.
	/// </remarks>
	public IRateLimiter? RateLimiter { get; init; }

	/// <summary>
	/// Gets the effective base URL for the Halo API: <see cref="BaseUrl"/> when one was supplied, otherwise
	/// the Halo-hosted PSA address derived from <see cref="Account"/>.
	/// </summary>
	internal string EffectiveBaseUrl => string.IsNullOrWhiteSpace(BaseUrl)
		? $"https://{Account}.halopsa.com"
		: BaseUrl.TrimEnd('/');

	internal void Validate()
	{
		ValidateRequiredFields();
		ValidateFormats();
		ValidateUserAgent();
		ValidateTimings();
	}

	private void ValidateRequiredFields()
	{
		if (string.IsNullOrWhiteSpace(Account))
		{
			throw new ArgumentException("Account cannot be null or empty.", nameof(Account));
		}

		if (string.IsNullOrWhiteSpace(ClientId))
		{
			throw new ArgumentException("ClientId cannot be null or empty.", nameof(ClientId));
		}

		if (string.IsNullOrWhiteSpace(ClientSecret))
		{
			throw new ArgumentException("ClientSecret cannot be null or empty.", nameof(ClientSecret));
		}
	}

	private void ValidateFormats()
	{
		if (!_guidRegex.IsMatch(ClientId))
		{
			throw new FormatException("ClientId must be a valid GUID format (xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx).");
		}

		if (!string.IsNullOrWhiteSpace(BaseUrl) && !IsAbsoluteHttpUrl(BaseUrl))
		{
			throw new FormatException($"BaseUrl must be an absolute URL using http or https, for example https://contoso.haloitsm.com. Got: {BaseUrl}");
		}
	}

	/// <summary>
	/// Returns true only for an absolute URL whose scheme is http or https.
	/// </summary>
	/// <remarks>
	/// <see cref="UriKind.Absolute"/> alone is not enough, and is OS-dependent: on Linux and macOS
	/// <c>Uri.TryCreate("/api", UriKind.Absolute, ...)</c> succeeds and yields the implicit file URI
	/// <c>file:///api</c>, whereas on Windows it fails. Requiring the scheme to be http or https rejects
	/// relative paths, UNC paths and every other scheme identically on every platform.
	/// </remarks>
	private static bool IsAbsoluteHttpUrl(string value)
		=> Uri.TryCreate(value, UriKind.Absolute, out var uri)
			&& (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);

	private void ValidateUserAgent()
	{
		if (string.IsNullOrWhiteSpace(UserAgent))
		{
			return;
		}

		using var probe = new HttpRequestMessage();

		if (!probe.Headers.UserAgent.TryParseAdd(UserAgent))
		{
			throw new ArgumentException($"UserAgent is not a valid User-Agent header value, for example ExampleProduct/1.0. Got: {UserAgent}", nameof(UserAgent));
		}
	}

	private void ValidateTimings()
	{
		if (RequestTimeout <= TimeSpan.Zero)
		{
			throw new ArgumentException("RequestTimeout must be greater than zero.", nameof(RequestTimeout));
		}

		if (MaxRetryAttempts < 0)
		{
			throw new ArgumentException("MaxRetryAttempts cannot be negative.", nameof(MaxRetryAttempts));
		}

		if (RetryDelay < TimeSpan.Zero)
		{
			throw new ArgumentException("RetryDelay cannot be negative.", nameof(RetryDelay));
		}

		if (MaxRetryDelay < RetryDelay)
		{
			throw new ArgumentException("MaxRetryDelay must be greater than or equal to RetryDelay.", nameof(MaxRetryDelay));
		}
	}

}
