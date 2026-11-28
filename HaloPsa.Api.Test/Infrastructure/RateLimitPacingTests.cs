using AwesomeAssertions;
using HaloPsa.Api.Exceptions;
using HaloPsa.Api.Http;
using HaloPsa.Api.Infrastructure;
using System.Net;
using static HaloPsa.Api.Test.Infrastructure.RateLimitTestSupport;

namespace HaloPsa.Api.Test.Infrastructure;

public class RateLimitPacingTests
{
	[Fact]
	public async Task EveryAttempt_IsPaced_IncludingRetries()
	{
		var limiter = new RecordingRateLimiter();
		var stub = new RateLimitStub(Statuses(HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK), HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 1, TimeSpan.FromSeconds(30)), () => stub);

		using var response = await http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		_ = response.StatusCode.Should().Be(HttpStatusCode.OK);
		_ = limiter.Applied.Should().Equal(_tokenRequest, _ticketsRequest, _ticketsRequest);
		_ = limiter.Responses.Should().Equal(HttpStatusCode.OK, HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK);
	}

	[Fact]
	public async Task The401Resend_IsPaced()
	{
		var limiter = new RecordingRateLimiter();
		var stub = new RateLimitStub(Statuses(HttpStatusCode.Unauthorized, HttpStatusCode.OK), HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromSeconds(30)), () => stub);

		using var response = await http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		_ = response.StatusCode.Should().Be(HttpStatusCode.OK);
		_ = limiter.Applied.Should().Equal(_tokenRequest, _ticketsRequest, _tokenRequest, _ticketsRequest);
	}

	[Fact]
	public async Task TheTokenRequest_IsPaced()
	{
		var limiter = new RecordingRateLimiter();
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromSeconds(30)), () => stub);

		using var response = await http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		_ = response.StatusCode.Should().Be(HttpStatusCode.OK);
		_ = limiter.Applied.Should().ContainSingle(request => request == _tokenRequest);
	}

	[Fact]
	public async Task TheTimeout_StartsAfterTheSlotIsAcquired()
	{
		var limiter = new RecordingRateLimiter { DelayBeforeSlot = TimeSpan.FromMilliseconds(300) };
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromMilliseconds(200)), () => stub);

		using var response = await http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		_ = response.StatusCode.Should().Be(HttpStatusCode.OK);
		_ = limiter.Failures.Should().BeEmpty();
	}

	[Fact]
	public async Task AStalledAttempt_TimesOutWithATimeoutInner()
	{
		var limiter = new RecordingRateLimiter();
		var stub = new RateLimitStub(async (_, cancellationToken) =>
		{
			await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);
			return new HttpResponseMessage(HttpStatusCode.OK);
		}, HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromMilliseconds(100)), () => stub);

		var act = () => http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		var thrown = (await act.Should().ThrowAsync<TaskCanceledException>()).Which;
		var timeout = thrown.InnerException.Should().BeOfType<TimeoutException>().Subject;
		_ = timeout.InnerException.Should().BeAssignableTo<OperationCanceledException>();
		_ = limiter.Failures.Should().ContainSingle().Which.Should().Be<TaskCanceledException>();
	}

	[Fact]
	public async Task CancellingWhileWaitingForASlot_NeverSends()
	{
		var limiter = new RecordingRateLimiter { DelayBeforeSlot = TimeSpan.FromSeconds(10) };
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.OK);
		using var handler = new RateLimitHandler(limiter, TimeSpan.FromSeconds(30), isTokenRequest: false) { InnerHandler = stub };
		using var invoker = new HttpMessageInvoker(handler, disposeHandler: false);
		using var request = new HttpRequestMessage(HttpMethod.Get, "https://example.halopsa.com/api/Tickets");
		using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
		cancellation.CancelAfter(TimeSpan.FromMilliseconds(100));

		var act = () => invoker.SendAsync(request, cancellation.Token);

		_ = await act.Should().ThrowAsync<OperationCanceledException>();
		_ = stub.CallCount.Should().Be(0);
		_ = limiter.Applied.Should().BeEmpty();
		_ = limiter.Failures.Should().BeEmpty();
		_ = limiter.Responses.Should().BeEmpty();
	}

	[Fact]
	public async Task CancellingTheTokenRequestsWaitForASlot_ReachesTheCallerAsACancellation()
	{
		var limiter = new RecordingRateLimiter { DelayBeforeSlot = TimeSpan.FromSeconds(10) };
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromSeconds(30)), () => stub);
		using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
		cancellation.CancelAfter(TimeSpan.FromMilliseconds(100));

		var act = () => http.GetAsync("/api/Tickets", cancellation.Token);

		_ = await act.Should().ThrowAsync<OperationCanceledException>();
		_ = stub.CallCount.Should().Be(0);
		_ = limiter.Applied.Should().BeEmpty();
		_ = limiter.Failures.Should().BeEmpty();
		_ = limiter.Responses.Should().BeEmpty();
	}

	[Fact]
	public async Task CancellingTheTokenRequest_WithoutALimiter_IsWrappedInAnAuthenticationException()
	{
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.OK) { TokenDelay = TimeSpan.FromSeconds(10) };
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter: null, maxRetryAttempts: 0, TimeSpan.FromSeconds(30)), () => stub);
		using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
		cancellation.CancelAfter(TimeSpan.FromMilliseconds(100));

		var act = () => http.GetAsync("/api/Tickets", cancellation.Token);

		var thrown = (await act.Should().ThrowExactlyAsync<AuthenticationException>()).Which;
		_ = thrown.InnerException.Should().BeAssignableTo<OperationCanceledException>();
	}

	[Fact]
	public async Task ATokenRequestThatTimesOutOnItsOwn_StillSurfacesAsAnAuthenticationException()
	{
		var limiter = new RecordingRateLimiter();
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.OK) { TokenDelay = TimeSpan.FromSeconds(10) };
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromMilliseconds(100)), () => stub);

		var act = () => http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		var thrown = (await act.Should().ThrowExactlyAsync<AuthenticationException>()).Which;
		_ = thrown.InnerException.Should().BeOfType<TaskCanceledException>().Which.InnerException.Should().BeOfType<TimeoutException>();
		_ = limiter.Failures.Should().ContainSingle();
	}

	[Fact]
	public async Task AGiveUp_PropagatesUnwrapped_AndTakesNoSlot()
	{
		var limiter = new RecordingRateLimiter { ThrowOnApply = new HaloRequestNotSentException("busy") };
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromSeconds(30)), () => stub);

		var act = () => http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		_ = await act.Should().ThrowExactlyAsync<HaloRequestNotSentException>();
		_ = stub.CallCount.Should().Be(0);
		_ = limiter.Applied.Should().BeEmpty();
		_ = limiter.Failures.Should().BeEmpty();
		_ = limiter.Responses.Should().BeEmpty();
	}

	[Fact]
	public async Task ACallerCancelledWait_GetsNoCallback_AndALimiterCountingPermitsStaysBalanced()
	{
		var limiter = new PermitCountingRateLimiter { DelayBeforeSlot = TimeSpan.FromSeconds(10) };
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.OK);
		using var handler = new RateLimitHandler(limiter, TimeSpan.FromSeconds(30), isTokenRequest: false) { InnerHandler = stub };
		using var invoker = new HttpMessageInvoker(handler, disposeHandler: false);
		using var request = new HttpRequestMessage(HttpMethod.Get, "https://example.halopsa.com/api/Tickets");
		using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
		cancellation.CancelAfter(TimeSpan.FromMilliseconds(100));

		var act = () => invoker.SendAsync(request, cancellation.Token);

		var thrown = (await act.Should().ThrowAsync<OperationCanceledException>()).Which;
		_ = thrown.CancellationToken.Should().Be(cancellation.Token);
		_ = stub.CallCount.Should().Be(0);
		_ = limiter.ResponseCalls.Should().Be(0);
		_ = limiter.SendFailedCalls.Should().Be(0);
		_ = limiter.LowestHeldPermits.Should().Be(0);
		_ = limiter.HeldPermits.Should().Be(0);
	}

	[Fact]
	public async Task ALimitersOwnCancellation_GetsNoCallback_IsRetried_AndALimiterCountingPermitsStaysBalanced()
	{
		var limiter = new PermitCountingRateLimiter { OwnCancellationPath = "/api/Tickets", OwnCancellationCount = 1 };
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 1, TimeSpan.FromSeconds(30)), () => stub);

		using var response = await http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		_ = response.StatusCode.Should().Be(HttpStatusCode.OK);
		_ = limiter.ApplyCalls.Should().Be(3);
		_ = limiter.ResponseCalls.Should().Be(2);
		_ = limiter.SendFailedCalls.Should().Be(0);
		_ = limiter.LowestHeldPermits.Should().Be(0);
		_ = limiter.HeldPermits.Should().Be(0);
	}

	[Fact]
	public async Task ALimitersOwnCancellationThatKeepsHappening_ReachesTheCallerAfterTheRetries_WithoutCallbacks()
	{
		var limiter = new PermitCountingRateLimiter { OwnCancellationPath = "/api/Tickets", OwnCancellationCount = int.MaxValue };
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 1, TimeSpan.FromSeconds(30)), () => stub);

		var act = () => http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		_ = await act.Should().ThrowAsync<TaskCanceledException>();
		_ = limiter.ApplyCalls.Should().Be(3);
		_ = limiter.ResponseCalls.Should().Be(1);
		_ = limiter.SendFailedCalls.Should().Be(0);
		_ = limiter.LowestHeldPermits.Should().Be(0);
		_ = limiter.HeldPermits.Should().Be(0);
	}

	[Fact]
	public async Task AnAttemptThatTookASlotAndTimedOut_GetsExactlyOneOnSendFailed()
	{
		var limiter = new PermitCountingRateLimiter();
		var stub = new RateLimitStub(Stall, HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromMilliseconds(100)), () => stub);

		var act = () => http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		_ = await act.Should().ThrowAsync<TaskCanceledException>();
		_ = limiter.ApplyCalls.Should().Be(2);
		_ = limiter.ResponseCalls.Should().Be(1);
		_ = limiter.SendFailedCalls.Should().Be(1);
		_ = limiter.LowestHeldPermits.Should().Be(0);
		_ = limiter.HeldPermits.Should().Be(0);
	}

	[Fact]
	public async Task AnAttemptThatTookASlotAndCouldNotStartItsTimeout_GetsExactlyOneOnSendFailed()
	{
		var limiter = new PermitCountingRateLimiter();
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromDays(60)), () => stub);

		var act = () => http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		var thrown = (await act.Should().ThrowExactlyAsync<AuthenticationException>()).Which;
		_ = thrown.InnerException.Should().BeOfType<ArgumentOutOfRangeException>();
		_ = stub.CallCount.Should().Be(0);
		_ = limiter.ApplyCalls.Should().Be(1);
		_ = limiter.ResponseCalls.Should().Be(0);
		_ = limiter.SendFailedCalls.Should().Be(1);
		_ = limiter.LowestHeldPermits.Should().Be(0);
		_ = limiter.HeldPermits.Should().Be(0);
	}

	[Fact]
	public async Task AnAttemptThatTookASlotAndFailedInTransit_GetsExactlyOneOnSendFailed()
	{
		var limiter = new PermitCountingRateLimiter();
		var stub = new RateLimitStub((_, _) => throw new HttpRequestException("connection reset"), HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromSeconds(30)), () => stub);

		var act = () => http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		_ = await act.Should().ThrowAsync<HttpRequestException>();
		_ = limiter.ApplyCalls.Should().Be(2);
		_ = limiter.ResponseCalls.Should().Be(1);
		_ = limiter.SendFailedCalls.Should().Be(1);
		_ = limiter.LowestHeldPermits.Should().Be(0);
		_ = limiter.HeldPermits.Should().Be(0);
	}
}
