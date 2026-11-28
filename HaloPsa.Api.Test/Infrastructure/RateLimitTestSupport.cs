using AwesomeAssertions;
using HaloPsa.Api.Exceptions;
using HaloPsa.Api.Http;
using HaloPsa.Api.Infrastructure;
using HaloPsa.Api.RateLimiting;
using Microsoft.Extensions.Logging;
using Refit;
using System.Net;
using System.Net.Http.Headers;

namespace HaloPsa.Api.Test.Infrastructure;

internal static class RateLimitTestSupport
{
	internal const string _tokenRequest = "POST /auth/token";
	internal const string TestClientId = "550e8400-e29b-41d4-a716-446655440000";
	internal const string TestClientSecret = "550e8400-e29b-41d4-a716-446655440000-123e4567-e89b-12d3-a456-426614174000";
	internal const string _ticketsRequest = "GET /api/Tickets";

	internal static RateLimitStub OkStub(TimeSpan tokenDelay = default) => new(Statuses(HttpStatusCode.OK), HttpStatusCode.OK) { TokenDelay = tokenDelay };

	internal static HttpClient CreateHttp(RateLimitStub stub, IRateLimiter? limiter, int maxRetryAttempts, TimeSpan requestTimeout)
		=> DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts, requestTimeout), () => stub);

	internal static Task<HttpResponseMessage> GetTicketsAsync(HttpClient http)
		=> GetTicketsUntilAsync(http, TestContext.Current.CancellationToken);

	internal static Task<HttpResponseMessage> GetTicketsUntilAsync(HttpClient http, CancellationToken cancellationToken)
		=> http.GetAsync("/api/Tickets", cancellationToken);

	internal static CancellationTokenSource CancelAfterShortDelay()
	{
		var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
		cancellation.CancelAfter(TimeSpan.FromMilliseconds(100));
		return cancellation;
	}

	internal static void AssertNothingWasSent(RateLimitStub stub, RecordingRateLimiter limiter)
	{
		_ = stub.CallCount.Should().Be(0);
		_ = limiter.Applied.Should().BeEmpty();
		_ = limiter.Failures.Should().BeEmpty();
		_ = limiter.Responses.Should().BeEmpty();
	}
	internal static RateLimitStub TooManyRequestsStub(HttpContent? content = null)
		=> new((_, _) =>
		{
			var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Content = content ?? new StringContent("slow down") };
			response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
			return Task.FromResult(response);
		}, HttpStatusCode.OK);

	internal static RateLimitStub TokenTooManyRequestsStub()
		=> new(Statuses(HttpStatusCode.OK), HttpStatusCode.TooManyRequests) { TokenRetryAfter = TimeSpan.FromSeconds(30) };

	internal static async Task<TException> StatusesThrowAsync<TException>(HttpClient http)
		where TException : Exception
	{
		var psa = new PsaApi(http, readOnly: false);

		var act = () => psa.Statuses.GetAllAsync(TestContext.Current.CancellationToken);

		return (await act.Should().ThrowExactlyAsync<TException>()).Which;
	}

	internal static HaloRateLimitException TokenRateLimitOf(ApiRequestException thrown)
	{
		var authentication = thrown.InnerException.Should().BeOfType<AuthenticationException>().Subject;
		return authentication.InnerException.Should().BeOfType<HaloRateLimitException>().Subject;
	}

	internal static Task<TException> GetTicketsThrowsAsync<TException>(HttpClient http)
		where TException : Exception
		=> ThrowsFromAsync<TException>(() => GetTicketsAsync(http), exact: false);

	internal static Task<TException> GetTicketsThrowsExactlyAsync<TException>(HttpClient http)
		where TException : Exception
		=> ThrowsFromAsync<TException>(() => GetTicketsAsync(http), exact: true);

	private static async Task<TException> ThrowsFromAsync<TException>(Func<Task> act, bool exact)
		where TException : Exception
		=> exact
			? (await act.Should().ThrowExactlyAsync<TException>()).Which
			: (await act.Should().ThrowAsync<TException>()).Which;

	internal static void AssertTokenRateLimitedOnce(ApiRequestException thrown, RateLimitStub stub)
	{
		_ = TokenRateLimitOf(thrown);
		_ = stub.TokenCalls.Should().Be(1);
		_ = stub.CallCount.Should().Be(1);
	}

	internal static void AssertNoInnerOfType(Exception thrown, params Type[] forbidden)
	{
		for (Exception? inner = thrown; inner is not null; inner = inner.InnerException)
		{
			foreach (var type in forbidden)
			{
				_ = inner.Should().NotBeOfType(type);
			}
		}
	}

	internal static void AssertTokenThenFailedAttempt(RecordingRateLimiter limiter)
	{
		_ = limiter.AppliedAttempts.Should().HaveCount(2);
		_ = limiter.FailedAttempts.Should().ContainSingle().Which.Should().BeSameAs(limiter.AppliedAttempts[1]);
		_ = limiter.RespondedAttempts.Should().ContainSingle().Which.Should().BeSameAs(limiter.AppliedAttempts[0]);
	}

	internal static async Task AssertStalledBodyTimesOutAsync(RateLimitStub stub, RecordingRateLimiter limiter)
	{
		using var http = CreateHttp(stub, limiter, 0, TimeSpan.FromMilliseconds(100));
		var stopwatch = System.Diagnostics.Stopwatch.StartNew();

		var thrown = await GetTicketsThrowsAsync<TaskCanceledException>(http);

		_ = thrown.InnerException.Should().BeOfType<TimeoutException>();
		_ = stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(5));
		_ = limiter.Failures.Should().ContainSingle().Which.Should().Be<TaskCanceledException>();
		_ = limiter.Responses.Should().Equal(HttpStatusCode.OK);
	}

	internal static RateLimitStub ConnectionResetStub()
		=> new((_, _) => throw new HttpRequestException("connection reset"), HttpStatusCode.OK);

	internal static RateLimitStub StubReturning(HttpStatusCode status, HttpContent content)
		=> new((_, _) => Task.FromResult(new HttpResponseMessage(status) { Content = content }), HttpStatusCode.OK);

	internal static async Task<OperationCanceledException> HandlerSendCancelledAsync(RateLimitStub stub, IRateLimiter limiter, CancellationTokenSource cancellation)
	{
		using var handler = new RateLimitHandler(limiter, TimeSpan.FromSeconds(30), isTokenRequest: false) { InnerHandler = stub };
		using var invoker = new HttpMessageInvoker(handler, disposeHandler: false);
		using var request = new HttpRequestMessage(HttpMethod.Get, "https://example.halopsa.com/api/Tickets");

		var act = () => invoker.SendAsync(request, cancellation.Token);

		return (await act.Should().ThrowAsync<OperationCanceledException>()).Which;
	}

	internal static IEnumerable<(string Path, bool IsTokenRequest)> PathsAndTokenFlags(RecordingRateLimiter limiter)
		=> limiter.AppliedAttempts.Select(attempt => (attempt.RequestUri!.AbsolutePath, attempt.IsTokenRequest));
	internal static async Task<OperationCanceledException> CancelledGetTicketsAsync(RateLimitStub stub, RecordingRateLimiter limiter, CancellationTokenSource cancellation)
	{
		using var http = CreateHttp(stub, limiter, 0, TimeSpan.FromSeconds(30));
		var act = () => GetTicketsUntilAsync(http, cancellation.Token);

		return (await act.Should().ThrowAsync<OperationCanceledException>()).Which;
	}

	internal static async Task<HttpResponseMessage> SendTicketsAsync(RateLimitStub stub, IRateLimiter? limiter, int maxRetryAttempts = 0, TimeSpan? requestTimeout = null)
	{
		using var http = CreateHttp(stub, limiter, maxRetryAttempts, requestTimeout ?? TimeSpan.FromSeconds(30));

		return await GetTicketsAsync(http);
	}

	internal static Task<TException> SendTicketsThrowsAsync<TException>(RateLimitStub stub, IRateLimiter? limiter, int maxRetryAttempts = 0, TimeSpan? requestTimeout = null)
		where TException : Exception
		=> ThrowsAsync<TException>(stub, limiter, maxRetryAttempts, requestTimeout, exact: false);

	internal static Task<TException> SendTicketsThrowsExactlyAsync<TException>(RateLimitStub stub, IRateLimiter? limiter, int maxRetryAttempts = 0, TimeSpan? requestTimeout = null)
		where TException : Exception
		=> ThrowsAsync<TException>(stub, limiter, maxRetryAttempts, requestTimeout, exact: true);

	private static async Task<TException> ThrowsAsync<TException>(RateLimitStub stub, IRateLimiter? limiter, int maxRetryAttempts, TimeSpan? requestTimeout, bool exact)
		where TException : Exception
	{
		using var http = CreateHttp(stub, limiter, maxRetryAttempts, requestTimeout ?? TimeSpan.FromSeconds(30));

		return exact
			? await GetTicketsThrowsExactlyAsync<TException>(http)
			: await GetTicketsThrowsAsync<TException>(http);
	}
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
			ClientId = TestClientId,
			ClientSecret = TestClientSecret,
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
