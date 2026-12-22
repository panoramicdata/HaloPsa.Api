using AwesomeAssertions;
using HaloPsa.Api.Exceptions;
using HaloPsa.Api.Http;
using HaloPsa.Api.Infrastructure;
using Refit;
using System.Net;
using System.Net.Http.Headers;
using static HaloPsa.Api.Test.Infrastructure.RateLimitTestSupport;

namespace HaloPsa.Api.Test.Infrastructure;

public class RateLimitFailureTests
{
	private readonly RecordingRateLimiter _limiter = new();

	[Fact]
	public async Task AnApiTooManyRequests_ReachesAPsaCallerAsAHaloRateLimitException_WithItsRetryAfter()
	{
		var stub = TooManyRequestsStub();
		using var http = CreateHttp(stub, new RecordingRateLimiter(), 3, TimeSpan.FromSeconds(30));
		var thrown = await StatusesThrowAsync<HaloRateLimitException>(http);
		_ = thrown.RetryAfterSeconds.Should().Be(30);
		_ = stub.CallCount.Should().Be(2);
	}

	[Fact]
	public async Task WithoutALimiter_AnApiTooManyRequests_IsRetried()
	{
		var stub = new RateLimitStub(Statuses(HttpStatusCode.TooManyRequests, HttpStatusCode.OK), HttpStatusCode.OK);
		using var response = await SendTicketsAsync(stub, limiter: null, 3);

		_ = response.StatusCode.Should().Be(HttpStatusCode.OK);
		_ = stub.CallCount.Should().Be(3);
	}

	[Fact]
	public async Task WithoutALimiter_AnApiTooManyRequestsThatPersists_IsRetriedThenReachesAPsaCallerWithoutRetryAfter()
	{
		var stub = TooManyRequestsStub();
		var options = CreateOptions(limiter: null, 3, TimeSpan.FromSeconds(30));
		// Each retry waits for the stub's 30-second Retry-After, capped here so the four attempts fit the timeout
		using var http = DefaultHttpClientFactory.Create(
			new HaloClientOptions
			{
				Account = options.Account,
				ClientId = options.ClientId,
				ClientSecret = options.ClientSecret,
				MaxRetryAttempts = options.MaxRetryAttempts,
				RetryDelay = options.RetryDelay,
				RequestTimeout = options.RequestTimeout,
				MaxRetryDelay = TimeSpan.FromMilliseconds(10)
			},
			() => stub);
		var thrown = await StatusesThrowAsync<HaloRateLimitException>(http);
		_ = thrown.RetryAfterSeconds.Should().BeNull();
		_ = stub.CallCount.Should().Be(5);
	}

	[Fact]
	public async Task AGiveUpOnTheTokenRequest_ReachesAPsaCallerUnwrapped()
	{
		var limiter = new RecordingRateLimiter { ThrowOnApply = new HaloRequestNotSentException("busy"), ThrowOnApplyForPath = "/auth/token" };
		var stub = OkStub();
		using var http = CreateHttp(stub, limiter, 0, TimeSpan.FromSeconds(30));
		_ = await StatusesThrowAsync<HaloRequestNotSentException>(http);
		_ = stub.CallCount.Should().Be(0);
	}

	[Fact]
	public async Task AGiveUpOnTheApiRequest_ReachesAPsaCallerUnwrapped_AfterTheTokenWasGranted()
	{
		var limiter = new RecordingRateLimiter { ThrowOnApply = new HaloRequestNotSentException("busy"), ThrowOnApplyForPath = "/api/Status" };
		var stub = OkStub();
		using var http = CreateHttp(stub, limiter, 0, TimeSpan.FromSeconds(30));
		_ = await StatusesThrowAsync<HaloRequestNotSentException>(http);
		_ = limiter.Applied.Should().Equal(_tokenRequest);
		_ = stub.CallCount.Should().Be(1);
	}

	[Fact]
	public async Task ATokenTooManyRequests_ReachesAPsaCallerInsideAnApiRequestException()
	{
		var stub = TokenTooManyRequestsStub();
		using var http = CreateHttp(stub, _limiter, 0, TimeSpan.FromSeconds(30));
		var thrown = await StatusesThrowAsync<ApiRequestException>(http);
		var rateLimit = TokenRateLimitOf(thrown);
		_ = rateLimit.RetryAfterSeconds.Should().Be(30);
	}

	[Fact]
	public async Task ATokenTooManyRequests_IsSentOnce_AndReachesAPsaCallerInsideAnApiRequestException_WithALimiter()
	{
		var stub = TokenTooManyRequestsStub();
		using var http = CreateHttp(stub, _limiter, 3, TimeSpan.FromSeconds(30));
		var thrown = await StatusesThrowAsync<ApiRequestException>(http);
		AssertTokenRateLimitedOnce(thrown, stub);
		_ = _limiter.Applied.Should().Equal(_tokenRequest);
	}

	[Fact]
	public async Task WithoutALimiter_ATokenTooManyRequests_IsSentOnce_AndReachesAPsaCallerInsideAnApiRequestException()
	{
		var stub = TokenTooManyRequestsStub();
		using var http = CreateHttp(stub, limiter: null, 3, TimeSpan.FromSeconds(30));
		var thrown = await StatusesThrowAsync<ApiRequestException>(http);
		AssertTokenRateLimitedOnce(thrown, stub);
	}

	[Fact]
	public async Task AGiveUp_IsNotLoggedAtError_WithRequestAndResponseLoggingOn()
	{
		var logger = new ListLogger();
		var limiter = new RecordingRateLimiter { ThrowOnApply = new HaloRequestNotSentException("busy"), ThrowOnApplyForPath = "/api/Tickets" };
		var stub = OkStub();
		var options = CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromSeconds(30), logger, logRequestsAndResponses: true);
		using var http = DefaultHttpClientFactory.Create(options, () => stub);

		_ = await GetTicketsThrowsExactlyAsync<HaloRequestNotSentException>(http);
		_ = logger.Levels.Should().NotContain(LogLevel.Error);
		_ = logger.Levels.Should().Contain(LogLevel.Warning);
	}

	[Fact]
	public async Task WithoutALimiter_ATokenRequestThatTimesOut_SurfacesAsAnAuthenticationException()
	{
		var stub = OkStub(tokenDelay: TimeSpan.FromSeconds(10));
		var thrown = await SendTicketsThrowsExactlyAsync<AuthenticationException>(stub, limiter: null, 0, TimeSpan.FromMilliseconds(100));
		_ = thrown.InnerException.Should().BeAssignableTo<OperationCanceledException>();
	}

	[Fact]
	public async Task AGetThatTimesOutPerAttempt_IsRetried_EachRetryTakingASlot()
	{
		var stub = new RateLimitStub(Stall, HttpStatusCode.OK);
		var thrown = await SendTicketsThrowsExactlyAsync<TaskCanceledException>(stub, _limiter, 1, TimeSpan.FromMilliseconds(100));
		_ = thrown.InnerException.Should().BeOfType<TimeoutException>();
		_ = _limiter.Applied.Should().Equal(_tokenRequest, _ticketsRequest, _ticketsRequest);
		_ = _limiter.Failures.Should().Equal(typeof(TaskCanceledException), typeof(TaskCanceledException));
	}

	[Fact]
	public async Task APostThatTimesOutPerAttempt_IsNotRetried()
	{
		var stub = new RateLimitStub(Stall, HttpStatusCode.OK);
		using var http = CreateHttp(stub, _limiter, 1, TimeSpan.FromMilliseconds(100));
		using var content = new StringContent("{}");

		var act = () => http.PostAsync("/api/Tickets", content, TestContext.Current.CancellationToken);

		var thrown = (await act.Should().ThrowExactlyAsync<TaskCanceledException>()).Which;
		_ = thrown.InnerException.Should().BeOfType<TimeoutException>();
		_ = _limiter.Applied.Should().Equal(_tokenRequest, "POST /api/Tickets");
		_ = _limiter.Failures.Should().ContainSingle();
	}

	[Fact]
	public async Task TheCallerCancellingMidAttempt_SurfacesAsTheCallersCancellation_NotATimeout()
	{
		using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
		var stub = new RateLimitStub(async (_, cancellationToken) =>
		{
			await cancellation.CancelAsync();
			await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
			return new HttpResponseMessage(HttpStatusCode.OK);
		}, HttpStatusCode.OK);
		var thrown = await CancelledGetTicketsAsync(stub, _limiter, cancellation);
		AssertNoInnerOfType(thrown, typeof(TimeoutException));

		_ = _limiter.Applied.Should().Equal(_tokenRequest, _ticketsRequest);
		_ = _limiter.Failures.Should().ContainSingle().Which.Should().BeAssignableTo<OperationCanceledException>();
	}

	[Fact]
	public async Task TheCallerCancellingWhileATooManyRequestsBodyIsRead_SurfacesAsTheCallersCancellation()
	{
		using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
		var stub = new RateLimitStub(async (_, _) =>
		{
			await cancellation.CancelAsync();
			var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Content = new RecordingContent { BodyDelay = TimeSpan.FromSeconds(10) } };
			response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
			return response;
		}, HttpStatusCode.OK);
		var thrown = await CancelledGetTicketsAsync(stub, _limiter, cancellation);
		AssertNoInnerOfType(thrown, typeof(TimeoutException), typeof(HaloRateLimitException));

		_ = _limiter.Failures.Should().ContainSingle().Which.Should().BeAssignableTo<OperationCanceledException>();
		_ = _limiter.Responses.Should().Equal(HttpStatusCode.OK);
	}

	[Fact]
	public async Task ABodyThatStallsPastTheTimeout_FailsTheAttemptAndDisposesTheResponse()
	{
		var content = new RecordingContent { BodyDelay = TimeSpan.FromSeconds(10) };
		var stub = StubReturning(HttpStatusCode.OK, content);
		await AssertStalledBodyTimesOutAsync(stub, _limiter);
		_ = content.IsDisposed.Should().BeTrue();
	}

	[Fact]
	public async Task ATooManyRequestsWhoseBodyStalls_IsReportedAsThe429_AndNeverRetried()
	{
		var content = new RecordingContent { BodyDelay = TimeSpan.FromSeconds(10) };
		var stub = TooManyRequestsStub(content);
		using var http = CreateHttp(stub, _limiter, 3, TimeSpan.FromMilliseconds(100));
		var psa = new PsaApi(http, readOnly: false);
		var stopwatch = System.Diagnostics.Stopwatch.StartNew();

		var act = () => psa.Statuses.GetAllAsync(TestContext.Current.CancellationToken);

		var thrown = (await act.Should().ThrowExactlyAsync<HaloRateLimitException>()).Which;
		_ = thrown.RetryAfterSeconds.Should().Be(30);
		_ = stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(5));
		_ = stub.CallCount.Should().Be(2);
		_ = _limiter.Responses.Should().Equal(HttpStatusCode.OK, HttpStatusCode.TooManyRequests);
		_ = _limiter.Failures.Should().BeEmpty();
		_ = content.IsDisposed.Should().BeTrue();
		_ = _limiter.AppliedAttempts.Should().HaveCount(2);
		AssertCallbacksReceivedTheAppliedInstances(_limiter);
	}

	[Fact]
	public async Task AServiceUnavailableWhoseBodyStalls_StillFailsTheAttempt_ReportingAFailureNotAResponse()
	{
		var stub = StubReturning(HttpStatusCode.ServiceUnavailable, new RecordingContent { BodyDelay = TimeSpan.FromSeconds(10) });
		await AssertStalledBodyTimesOutAsync(stub, _limiter);
	}

	[Fact]
	public async Task AnOnResponseThatThrows_DisposesTheResponse()
	{
		var limiter = new RecordingRateLimiter { ThrowOnResponse = new InvalidOperationException("limiter bug"), ThrowOnResponseForPath = "/api/Tickets" };
		var content = new RecordingContent();
		var stub = StubReturning(HttpStatusCode.OK, content);
		_ = await SendTicketsThrowsExactlyAsync<InvalidOperationException>(stub, limiter);
		_ = content.IsDisposed.Should().BeTrue();
	}

	[Fact]
	public async Task ATokenTooManyRequests_ReachesOnResponse()
	{
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.TooManyRequests);
		_ = await SendTicketsThrowsExactlyAsync<AuthenticationException>(stub, _limiter);
		_ = _limiter.Responses.Should().Equal(HttpStatusCode.TooManyRequests);
	}
}
