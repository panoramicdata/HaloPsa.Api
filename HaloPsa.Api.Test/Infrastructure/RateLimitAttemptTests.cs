using AwesomeAssertions;
using HaloPsa.Api.Http;
using HaloPsa.Api.Infrastructure;
using HaloPsa.Api.RateLimiting;
using System.Net;
using System.Net.Http.Headers;
using static HaloPsa.Api.Test.Infrastructure.RateLimitTestSupport;

namespace HaloPsa.Api.Test.Infrastructure;

public class RateLimitAttemptTests
{
	private readonly RecordingRateLimiter _limiter = new();

	[Fact]
	public void WithoutALimiter_TheOuterTimeoutIsRequestTimeout()
	{
		var timeout = TimeSpan.FromSeconds(12);

		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter: null, maxRetryAttempts: 0, timeout), () => OkStub());

		_ = http.Timeout.Should().Be(timeout);
	}

	[Fact]
	public void WithALimiter_TheOuterTimeoutIsInfinite()
	{
		using var http = DefaultHttpClientFactory.Create(
			CreateOptions(new RecordingRateLimiter(), maxRetryAttempts: 0, TimeSpan.FromSeconds(12)),
			() => OkStub());

		_ = http.Timeout.Should().Be(Timeout.InfiniteTimeSpan);
	}

	[Fact]
	public async Task EveryAttemptIncludingRetries_GetsADistinctAttempt_AndItsCallbackReceivesThatInstance()
	{
		var stub = new RateLimitStub(Statuses(HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK), HttpStatusCode.OK);
		using var response = await SendTicketsAsync(stub, _limiter, 1);

		_ = _limiter.AppliedAttempts.Should().HaveCount(3);
		_ = _limiter.AppliedAttempts.Cast<object>().Distinct(ReferenceEqualityComparer.Instance).Should().HaveCount(3);
		AssertCallbacksReceivedTheAppliedInstances(_limiter);
	}

	[Fact]
	public async Task The401Resend_GetsItsOwnAttempts_AndTheirCallbacksReceiveThoseInstances()
	{
		var stub = new RateLimitStub(Statuses(HttpStatusCode.Unauthorized, HttpStatusCode.OK), HttpStatusCode.OK);
		using var response = await SendTicketsAsync(stub, _limiter);

		_ = _limiter.AppliedAttempts.Should().HaveCount(4);
		_ = _limiter.AppliedAttempts.Cast<object>().Distinct(ReferenceEqualityComparer.Instance).Should().HaveCount(4);
		AssertCallbacksReceivedTheAppliedInstances(_limiter);
	}

	[Fact]
	public async Task AFailedAttempt_ReachesOnSendFailedWithTheInstanceItWasAppliedWith()
	{
		var stub = new RateLimitStub(Stall, HttpStatusCode.OK);
		_ = await SendTicketsThrowsAsync<TaskCanceledException>(stub, _limiter, 0, TimeSpan.FromMilliseconds(100));
		AssertTokenThenFailedAttempt(_limiter);
	}

	[Fact]
	public async Task AnAttemptThatFailedInTransit_ReachesOnSendFailedWithTheInstanceItWasAppliedWith()
	{
		var stub = ConnectionResetStub();
		_ = await SendTicketsThrowsAsync<HttpRequestException>(stub, _limiter);
		AssertTokenThenFailedAttempt(_limiter);
	}

	[Fact]
	public async Task OnlyTheTokenRequest_IsMarkedAsATokenRequest()
	{
		var stub = OkStub();
		using var response = await SendTicketsAsync(stub, _limiter);

		_ = PathsAndTokenFlags(_limiter).Should().Equal(("/auth/token", true), ("/api/Tickets", false));
	}

	[Fact]
	public async Task AHandlerBuiltAsTheTokenHandler_MarksEveryAttemptAsATokenRequest_WhateverTheUri()
	{
		var stub = OkStub();
		using var handler = new RateLimitHandler(_limiter, TimeSpan.FromSeconds(30), isTokenRequest: true) { InnerHandler = stub };
		using var invoker = new HttpMessageInvoker(handler, disposeHandler: false);
		using var request = new HttpRequestMessage(HttpMethod.Get, "https://example.halopsa.com/api/Tickets");

		using var response = await invoker.SendAsync(request, TestContext.Current.CancellationToken);

		_ = _limiter.AppliedAttempts.Should().ContainSingle().Which.IsTokenRequest.Should().BeTrue();
	}

	[Fact]
	public async Task AHandlerBuiltAsTheMainHandler_DoesNotMarkATokenUriAsATokenRequest()
	{
		var stub = OkStub();
		using var handler = new RateLimitHandler(_limiter, TimeSpan.FromSeconds(30), isTokenRequest: false) { InnerHandler = stub };
		using var invoker = new HttpMessageInvoker(handler, disposeHandler: false);
		using var request = new HttpRequestMessage(HttpMethod.Post, "https://example.halopsa.com/auth/token");

		using var response = await invoker.SendAsync(request, TestContext.Current.CancellationToken);

		_ = _limiter.AppliedAttempts.Should().ContainSingle().Which.IsTokenRequest.Should().BeFalse();
	}

	[Fact]
	public async Task AnApiRequestToAnAuthPath_ThroughTheMainClient_IsNotMarkedAsATokenRequest()
	{
		var stub = OkStub();
		using var http = CreateHttp(stub, _limiter, 0, TimeSpan.FromSeconds(30));

		using var response = await http.GetAsync("/auth/info", TestContext.Current.CancellationToken);

		_ = PathsAndTokenFlags(_limiter).Should().Equal(("/auth/info", false));
	}

	[Fact]
	public async Task AnAttempt_CarriesTheMethodAndUriOfTheRequestSent()
	{
		var stub = OkStub();
		using var http = CreateHttp(stub, _limiter, 0, TimeSpan.FromSeconds(30));
		using var content = new StringContent("{}");

		using var response = await http.PostAsync("/api/Tickets?count=5", content, TestContext.Current.CancellationToken);

		var tokenAttempt = _limiter.AppliedAttempts[0];
		_ = tokenAttempt.Method.Should().Be(HttpMethod.Post);
		_ = tokenAttempt.RequestUri.Should().Be(new Uri("https://example.halopsa.com/auth/token"));
		var apiAttempt = _limiter.AppliedAttempts[1];
		_ = apiAttempt.Method.Should().Be(HttpMethod.Post);
		_ = apiAttempt.RequestUri.Should().Be(new Uri("https://example.halopsa.com/api/Tickets?count=5"));
	}

	[Fact]
	public async Task TheResponseView_CarriesTheStatusAndARetryAfterGivenAsADelay()
	{
		var view = await SendAndGetResponseViewAsync(HttpStatusCode.TooManyRequests, new RetryConditionHeaderValue(TimeSpan.FromSeconds(30)));

		_ = view.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
		_ = view.RetryAfter.Should().NotBeNull();
		_ = view.RetryAfter!.Delta.Should().Be(TimeSpan.FromSeconds(30));
		_ = view.RetryAfter.Date.Should().BeNull();
	}

	[Fact]
	public async Task TheResponseView_CarriesARetryAfterGivenAsADate()
	{
		var date = new DateTimeOffset(2030, 1, 2, 3, 4, 5, TimeSpan.Zero);

		var view = await SendAndGetResponseViewAsync(HttpStatusCode.ServiceUnavailable, new RetryConditionHeaderValue(date));

		_ = view.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
		_ = view.RetryAfter.Should().NotBeNull();
		_ = view.RetryAfter!.Date.Should().Be(date);
		_ = view.RetryAfter.Delta.Should().BeNull();
	}

	[Fact]
	public async Task TheResponseView_HasNoRetryAfterWhenTheResponseHadNone()
	{
		var view = await SendAndGetResponseViewAsync(HttpStatusCode.OK, retryAfter: null);

		_ = view.StatusCode.Should().Be(HttpStatusCode.OK);
		_ = view.RetryAfter.Should().BeNull();
	}



	private async Task<RateLimitResponse> SendAndGetResponseViewAsync(HttpStatusCode status, RetryConditionHeaderValue? retryAfter)
	{
		var stub = new RateLimitStub((_, _) =>
		{
			var response = new HttpResponseMessage(status) { Content = new StringContent("{}") };
			response.Headers.RetryAfter = retryAfter;
			return Task.FromResult(response);
		}, HttpStatusCode.OK);
		using var response = await SendTicketsAsync(stub, _limiter);

		return _limiter.ResponseViews[^1];
	}
}
