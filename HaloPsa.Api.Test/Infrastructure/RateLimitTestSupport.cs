using AwesomeAssertions;
using HaloPsa.Api.Http;
using HaloPsa.Api.RateLimiting;
using Microsoft.Extensions.Logging;
using System.Net;

namespace HaloPsa.Api.Test.Infrastructure;

internal static class RateLimitTestSupport
{
	internal const string _tokenRequest = "POST /auth/token";
	internal const string _ticketsRequest = "GET /api/Tickets";

	internal static void AssertCallbacksReceivedTheAppliedInstances(RecordingRateLimiter limiter)
	{
		_ = limiter.FailedAttempts.Should().BeEmpty();
		_ = limiter.RespondedAttempts.Should().HaveCount(limiter.AppliedAttempts.Count);

		for (var i = 0; i < limiter.AppliedAttempts.Count; i++)
		{
			_ = limiter.RespondedAttempts[i].Should().BeSameAs(limiter.AppliedAttempts[i]);
		}
	}

	internal static HaloClientOptions CreateOptions(IRateLimiter? limiter, int maxRetryAttempts, TimeSpan requestTimeout)
		=> CreateOptions(limiter, maxRetryAttempts, requestTimeout, logger: null, logRequestsAndResponses: false);

	internal static HaloClientOptions CreateOptions(IRateLimiter? limiter, int maxRetryAttempts, TimeSpan requestTimeout, ILogger? logger, bool logRequestsAndResponses)
		=> new()
		{
			Logger = logger,
			EnableRequestLogging = logRequestsAndResponses,
			EnableResponseLogging = logRequestsAndResponses,
			Account = "example",
			ClientId = "550e8400-e29b-41d4-a716-446655440000",
			ClientSecret = "550e8400-e29b-41d4-a716-446655440000-123e4567-e89b-12d3-a456-426614174000",
			RateLimiter = limiter,
			MaxRetryAttempts = maxRetryAttempts,
			RetryDelay = TimeSpan.FromMilliseconds(1),
			RequestTimeout = requestTimeout
		};

	internal static Func<int, CancellationToken, Task<HttpResponseMessage>> Statuses(params HttpStatusCode[] responseCodes)
		=> (call, _) => Task.FromResult(new HttpResponseMessage(responseCodes[Math.Min(call, responseCodes.Length - 1)])
		{
			Content = new StringContent("{}")
		});

	internal static async Task<HttpResponseMessage> Stall(int call, CancellationToken cancellationToken)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(call);
		await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken).ConfigureAwait(false);
		return new HttpResponseMessage(HttpStatusCode.OK);
	}
}
