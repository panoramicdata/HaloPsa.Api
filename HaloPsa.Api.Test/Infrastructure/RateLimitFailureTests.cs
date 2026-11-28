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
	[Fact]
	public async Task AnApiTooManyRequests_ReachesAPsaCallerAsAHaloRateLimitException_WithItsRetryAfter()
	{
		var stub = new RateLimitStub((_, _) =>
		{
			var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Content = new StringContent("slow down") };
			response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
			return Task.FromResult(response);
		}, HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(new RecordingRateLimiter(), maxRetryAttempts: 3, TimeSpan.FromSeconds(30)), () => stub);
		var psa = new PsaApi(http, readOnly: false);

		var act = () => psa.Statuses.GetAllAsync(TestContext.Current.CancellationToken);

		var thrown = (await act.Should().ThrowExactlyAsync<HaloRateLimitException>()).Which;
		_ = thrown.RetryAfterSeconds.Should().Be(30);
		_ = stub.CallCount.Should().Be(2);
	}

	[Fact]
	public async Task WithoutALimiter_AnApiTooManyRequests_IsRetried()
	{
		var stub = new RateLimitStub(Statuses(HttpStatusCode.TooManyRequests, HttpStatusCode.OK), HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter: null, maxRetryAttempts: 3, TimeSpan.FromSeconds(30)), () => stub);

		using var response = await http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		_ = response.StatusCode.Should().Be(HttpStatusCode.OK);
		_ = stub.CallCount.Should().Be(3);
	}

	[Fact]
	public async Task WithoutALimiter_AnApiTooManyRequestsThatPersists_IsRetriedThenReachesAPsaCallerWithoutRetryAfter()
	{
		var stub = new RateLimitStub((_, _) =>
		{
			var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Content = new StringContent("slow down") };
			response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
			return Task.FromResult(response);
		}, HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter: null, maxRetryAttempts: 3, TimeSpan.FromSeconds(30)), () => stub);
		var psa = new PsaApi(http, readOnly: false);

		var act = () => psa.Statuses.GetAllAsync(TestContext.Current.CancellationToken);

		var thrown = (await act.Should().ThrowExactlyAsync<HaloRateLimitException>()).Which;
		_ = thrown.RetryAfterSeconds.Should().BeNull();
		_ = stub.CallCount.Should().Be(5);
	}

	[Fact]
	public async Task AGiveUpOnTheTokenRequest_ReachesAPsaCallerUnwrapped()
	{
		var limiter = new RecordingRateLimiter { ThrowOnApply = new HaloRequestNotSentException("busy"), ThrowOnApplyForPath = "/auth/token" };
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromSeconds(30)), () => stub);
		var psa = new PsaApi(http, readOnly: false);

		var act = () => psa.Statuses.GetAllAsync(TestContext.Current.CancellationToken);

		_ = await act.Should().ThrowExactlyAsync<HaloRequestNotSentException>();
		_ = stub.CallCount.Should().Be(0);
	}

	[Fact]
	public async Task AGiveUpOnTheApiRequest_ReachesAPsaCallerUnwrapped_AfterTheTokenWasGranted()
	{
		var limiter = new RecordingRateLimiter { ThrowOnApply = new HaloRequestNotSentException("busy"), ThrowOnApplyForPath = "/api/Status" };
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromSeconds(30)), () => stub);
		var psa = new PsaApi(http, readOnly: false);

		var act = () => psa.Statuses.GetAllAsync(TestContext.Current.CancellationToken);

		_ = await act.Should().ThrowExactlyAsync<HaloRequestNotSentException>();
		_ = limiter.Applied.Should().Equal(_tokenRequest);
		_ = stub.CallCount.Should().Be(1);
	}

	[Fact]
	public async Task ATokenTooManyRequests_ReachesAPsaCallerInsideAnApiRequestException()
	{
		var limiter = new RecordingRateLimiter();
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.TooManyRequests) { TokenRetryAfter = TimeSpan.FromSeconds(30) };
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromSeconds(30)), () => stub);
		var psa = new PsaApi(http, readOnly: false);

		var act = () => psa.Statuses.GetAllAsync(TestContext.Current.CancellationToken);

		var thrown = (await act.Should().ThrowExactlyAsync<ApiRequestException>()).Which;
		var authentication = thrown.InnerException.Should().BeOfType<AuthenticationException>().Subject;
		var rateLimit = authentication.InnerException.Should().BeOfType<HaloRateLimitException>().Subject;
		_ = rateLimit.RetryAfterSeconds.Should().Be(30);
	}

	[Fact]
	public async Task ATokenTooManyRequests_IsSentOnce_AndReachesAPsaCallerInsideAnApiRequestException_WithALimiter()
	{
		var limiter = new RecordingRateLimiter();
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.TooManyRequests) { TokenRetryAfter = TimeSpan.FromSeconds(30) };
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 3, TimeSpan.FromSeconds(30)), () => stub);
		var psa = new PsaApi(http, readOnly: false);

		var act = () => psa.Statuses.GetAllAsync(TestContext.Current.CancellationToken);

		var thrown = (await act.Should().ThrowExactlyAsync<ApiRequestException>()).Which;
		var authentication = thrown.InnerException.Should().BeOfType<AuthenticationException>().Subject;
		_ = authentication.InnerException.Should().BeOfType<HaloRateLimitException>();
		_ = stub.TokenCalls.Should().Be(1);
		_ = stub.CallCount.Should().Be(1);
		_ = limiter.Applied.Should().Equal(_tokenRequest);
	}

	[Fact]
	public async Task WithoutALimiter_ATokenTooManyRequests_IsSentOnce_AndReachesAPsaCallerInsideAnApiRequestException()
	{
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.TooManyRequests) { TokenRetryAfter = TimeSpan.FromSeconds(30) };
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter: null, maxRetryAttempts: 3, TimeSpan.FromSeconds(30)), () => stub);
		var psa = new PsaApi(http, readOnly: false);

		var act = () => psa.Statuses.GetAllAsync(TestContext.Current.CancellationToken);

		var thrown = (await act.Should().ThrowExactlyAsync<ApiRequestException>()).Which;
		var authentication = thrown.InnerException.Should().BeOfType<AuthenticationException>().Subject;
		_ = authentication.InnerException.Should().BeOfType<HaloRateLimitException>();
		_ = stub.TokenCalls.Should().Be(1);
		_ = stub.CallCount.Should().Be(1);
	}

	[Fact]
	public async Task AGiveUp_IsNotLoggedAtError_WithRequestAndResponseLoggingOn()
	{
		var logger = new ListLogger();
		var limiter = new RecordingRateLimiter { ThrowOnApply = new HaloRequestNotSentException("busy"), ThrowOnApplyForPath = "/api/Tickets" };
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.OK);
		var options = CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromSeconds(30), logger, logRequestsAndResponses: true);
		using var http = DefaultHttpClientFactory.Create(options, () => stub);

		var act = () => http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		_ = await act.Should().ThrowExactlyAsync<HaloRequestNotSentException>();
		_ = logger.Levels.Should().NotContain(LogLevel.Error);
		_ = logger.Levels.Should().Contain(LogLevel.Warning);
	}

	[Fact]
	public async Task WithoutALimiter_ATokenRequestThatTimesOut_SurfacesAsAnAuthenticationException()
	{
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.OK) { TokenDelay = TimeSpan.FromSeconds(10) };
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter: null, maxRetryAttempts: 0, TimeSpan.FromMilliseconds(100)), () => stub);

		var act = () => http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		var thrown = (await act.Should().ThrowExactlyAsync<AuthenticationException>()).Which;
		_ = thrown.InnerException.Should().BeAssignableTo<OperationCanceledException>();
	}

	[Fact]
	public async Task AGetThatTimesOutPerAttempt_IsRetried_EachRetryTakingASlot()
	{
		var limiter = new RecordingRateLimiter();
		var stub = new RateLimitStub(Stall, HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 1, TimeSpan.FromMilliseconds(100)), () => stub);

		var act = () => http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		var thrown = (await act.Should().ThrowExactlyAsync<TaskCanceledException>()).Which;
		_ = thrown.InnerException.Should().BeOfType<TimeoutException>();
		_ = limiter.Applied.Should().Equal(_tokenRequest, _ticketsRequest, _ticketsRequest);
		_ = limiter.Failures.Should().Equal(typeof(TaskCanceledException), typeof(TaskCanceledException));
	}

	[Fact]
	public async Task APostThatTimesOutPerAttempt_IsNotRetried()
	{
		var limiter = new RecordingRateLimiter();
		var stub = new RateLimitStub(Stall, HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 1, TimeSpan.FromMilliseconds(100)), () => stub);
		using var content = new StringContent("{}");

		var act = () => http.PostAsync("/api/Tickets", content, TestContext.Current.CancellationToken);

		var thrown = (await act.Should().ThrowExactlyAsync<TaskCanceledException>()).Which;
		_ = thrown.InnerException.Should().BeOfType<TimeoutException>();
		_ = limiter.Applied.Should().Equal(_tokenRequest, "POST /api/Tickets");
		_ = limiter.Failures.Should().ContainSingle();
	}

	[Fact]
	public async Task TheCallerCancellingMidAttempt_SurfacesAsTheCallersCancellation_NotATimeout()
	{
		var limiter = new RecordingRateLimiter();
		using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
		var stub = new RateLimitStub(async (_, cancellationToken) =>
		{
			await cancellation.CancelAsync();
			await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
			return new HttpResponseMessage(HttpStatusCode.OK);
		}, HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromSeconds(30)), () => stub);
		var act = () => http.GetAsync("/api/Tickets", cancellation.Token);

		var thrown = (await act.Should().ThrowAsync<OperationCanceledException>()).Which;
		for (Exception? inner = thrown; inner is not null; inner = inner.InnerException)
		{
			_ = inner.Should().NotBeOfType<TimeoutException>();
		}

		_ = limiter.Applied.Should().Equal(_tokenRequest, _ticketsRequest);
		_ = limiter.Failures.Should().ContainSingle().Which.Should().BeAssignableTo<OperationCanceledException>();
	}

	[Fact]
	public async Task TheCallerCancellingWhileATooManyRequestsBodyIsRead_SurfacesAsTheCallersCancellation()
	{
		var limiter = new RecordingRateLimiter();
		using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
		var stub = new RateLimitStub(async (_, _) =>
		{
			await cancellation.CancelAsync();
			var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Content = new RecordingContent { BodyDelay = TimeSpan.FromSeconds(10) } };
			response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
			return response;
		}, HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromSeconds(30)), () => stub);
		var act = () => http.GetAsync("/api/Tickets", cancellation.Token);

		var thrown = (await act.Should().ThrowAsync<OperationCanceledException>()).Which;
		for (Exception? inner = thrown; inner is not null; inner = inner.InnerException)
		{
			_ = inner.Should().NotBeOfType<TimeoutException>();
			_ = inner.Should().NotBeOfType<HaloRateLimitException>();
		}

		_ = limiter.Failures.Should().ContainSingle().Which.Should().BeAssignableTo<OperationCanceledException>();
		_ = limiter.Responses.Should().Equal(HttpStatusCode.OK);
	}

	[Fact]
	public async Task ABodyThatStallsPastTheTimeout_FailsTheAttemptAndDisposesTheResponse()
	{
		var limiter = new RecordingRateLimiter();
		var content = new RecordingContent { BodyDelay = TimeSpan.FromSeconds(10) };
		var stub = new RateLimitStub((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content }), HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromMilliseconds(100)), () => stub);
		var stopwatch = System.Diagnostics.Stopwatch.StartNew();

		var act = () => http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		var thrown = (await act.Should().ThrowAsync<TaskCanceledException>()).Which;
		_ = thrown.InnerException.Should().BeOfType<TimeoutException>();
		_ = stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(5));
		_ = limiter.Failures.Should().ContainSingle().Which.Should().Be<TaskCanceledException>();
		_ = limiter.Responses.Should().Equal(HttpStatusCode.OK);
		_ = content.IsDisposed.Should().BeTrue();
	}

	[Fact]
	public async Task ATooManyRequestsWhoseBodyStalls_IsReportedAsThe429_AndNeverRetried()
	{
		var limiter = new RecordingRateLimiter();
		var content = new RecordingContent { BodyDelay = TimeSpan.FromSeconds(10) };
		var stub = new RateLimitStub((_, _) =>
		{
			var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Content = content };
			response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
			return Task.FromResult(response);
		}, HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 3, TimeSpan.FromMilliseconds(100)), () => stub);
		var psa = new PsaApi(http, readOnly: false);
		var stopwatch = System.Diagnostics.Stopwatch.StartNew();

		var act = () => psa.Statuses.GetAllAsync(TestContext.Current.CancellationToken);

		var thrown = (await act.Should().ThrowExactlyAsync<HaloRateLimitException>()).Which;
		_ = thrown.RetryAfterSeconds.Should().Be(30);
		_ = stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(5));
		_ = stub.CallCount.Should().Be(2);
		_ = limiter.Responses.Should().Equal(HttpStatusCode.OK, HttpStatusCode.TooManyRequests);
		_ = limiter.Failures.Should().BeEmpty();
		_ = content.IsDisposed.Should().BeTrue();
		_ = limiter.AppliedAttempts.Should().HaveCount(2);
		AssertCallbacksReceivedTheAppliedInstances(limiter);
	}

	[Fact]
	public async Task AServiceUnavailableWhoseBodyStalls_StillFailsTheAttempt_ReportingAFailureNotAResponse()
	{
		var limiter = new RecordingRateLimiter();
		var stub = new RateLimitStub((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) { Content = new RecordingContent { BodyDelay = TimeSpan.FromSeconds(10) } }), HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromMilliseconds(100)), () => stub);
		var stopwatch = System.Diagnostics.Stopwatch.StartNew();

		var act = () => http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		var thrown = (await act.Should().ThrowAsync<TaskCanceledException>()).Which;
		_ = thrown.InnerException.Should().BeOfType<TimeoutException>();
		_ = stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(5));
		_ = limiter.Failures.Should().ContainSingle().Which.Should().Be<TaskCanceledException>();
		_ = limiter.Responses.Should().Equal(HttpStatusCode.OK);
	}

	[Fact]
	public async Task AnOnResponseThatThrows_DisposesTheResponse()
	{
		var limiter = new RecordingRateLimiter { ThrowOnResponse = new InvalidOperationException("limiter bug"), ThrowOnResponseForPath = "/api/Tickets" };
		var content = new RecordingContent();
		var stub = new RateLimitStub((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content }), HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromSeconds(30)), () => stub);

		var act = () => http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		_ = await act.Should().ThrowExactlyAsync<InvalidOperationException>();
		_ = content.IsDisposed.Should().BeTrue();
	}

	[Fact]
	public async Task ATokenTooManyRequests_ReachesOnResponse()
	{
		var limiter = new RecordingRateLimiter();
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.TooManyRequests);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromSeconds(30)), () => stub);

		var act = () => http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		_ = await act.Should().ThrowExactlyAsync<AuthenticationException>();
		_ = limiter.Responses.Should().Equal(HttpStatusCode.TooManyRequests);
	}
}
