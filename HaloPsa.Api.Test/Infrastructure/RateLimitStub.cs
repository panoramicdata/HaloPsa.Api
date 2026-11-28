using System.Net;
using System.Net.Http.Headers;

namespace HaloPsa.Api.Test.Infrastructure;

internal sealed class RateLimitStub(Func<int, CancellationToken, Task<HttpResponseMessage>> api, HttpStatusCode tokenStatus) : HttpMessageHandler
{
	private int _apiCalls;

	/// <summary>
	/// How long a token request takes to be answered; the wait ends early when the request is cancelled
	/// </summary>
	public TimeSpan TokenDelay { get; init; } = TimeSpan.Zero;

	/// <summary>
	/// The Retry-After sent with a non-OK token response, when set
	/// </summary>
	public TimeSpan? TokenRetryAfter { get; init; }

	/// <summary>
	/// Every request that reached the transport, token requests included
	/// </summary>
	public int CallCount { get; private set; }

	/// <summary>
	/// The token requests that reached the transport
	/// </summary>
	public int TokenCalls { get; private set; }

	protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		CallCount++;

		if (request.RequestUri!.AbsolutePath == "/auth/token")
		{
			TokenCalls++;

			if (TokenDelay > TimeSpan.Zero)
			{
				await Task.Delay(TokenDelay, cancellationToken).ConfigureAwait(false);
			}

			var tokenResponse = new HttpResponseMessage(tokenStatus)
			{
				Content = new StringContent(tokenStatus == HttpStatusCode.OK
					? """{"access_token":"stub-token","token_type":"Bearer","expires_in":3600}"""
					: "slow down")
			};

			if (TokenRetryAfter is { } retryAfter)
			{
				tokenResponse.Headers.RetryAfter = new RetryConditionHeaderValue(retryAfter);
			}

			return tokenResponse;
		}

		return await api(_apiCalls++, cancellationToken).ConfigureAwait(false);
	}
}
