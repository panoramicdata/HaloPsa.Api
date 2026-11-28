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
	[Fact]
	public void WithoutALimiter_TheOuterTimeoutIsRequestTimeout()
	{
		var timeout = TimeSpan.FromSeconds(12);

		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter: null, maxRetryAttempts: 0, timeout), () => new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.OK));

		_ = http.Timeout.Should().Be(timeout);
	}

	[Fact]
	public void WithALimiter_TheOuterTimeoutIsInfinite()
	{
		using var http = DefaultHttpClientFactory.Create(
			CreateOptions(new RecordingRateLimiter(), maxRetryAttempts: 0, TimeSpan.FromSeconds(12)),
			() => new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.OK));

		_ = http.Timeout.Should().Be(Timeout.InfiniteTimeSpan);
	}

	[Fact]
	public async Task EveryAttemptIncludingRetries_GetsADistinctAttempt_AndItsCallbackReceivesThatInstance()
	{
		var limiter = new RecordingRateLimiter();
		var stub = new RateLimitStub(Statuses(HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK), HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 1, TimeSpan.FromSeconds(30)), () => stub);

		using var response = await http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		_ = limiter.AppliedAttempts.Should().HaveCount(3);
		_ = limiter.AppliedAttempts.Cast<object>().Distinct(ReferenceEqualityComparer.Instance).Should().HaveCount(3);
		AssertCallbacksReceivedTheAppliedInstances(limiter);
	}

	[Fact]
	public async Task The401Resend_GetsItsOwnAttempts_AndTheirCallbacksReceiveThoseInstances()
	{
		var limiter = new RecordingRateLimiter();
		var stub = new RateLimitStub(Statuses(HttpStatusCode.Unauthorized, HttpStatusCode.OK), HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromSeconds(30)), () => stub);

		using var response = await http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		_ = limiter.AppliedAttempts.Should().HaveCount(4);
		_ = limiter.AppliedAttempts.Cast<object>().Distinct(ReferenceEqualityComparer.Instance).Should().HaveCount(4);
		AssertCallbacksReceivedTheAppliedInstances(limiter);
	}

	[Fact]
	public async Task AFailedAttempt_ReachesOnSendFailedWithTheInstanceItWasAppliedWith()
	{
		var limiter = new RecordingRateLimiter();
		var stub = new RateLimitStub(Stall, HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromMilliseconds(100)), () => stub);

		var act = () => http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		_ = await act.Should().ThrowAsync<TaskCanceledException>();
		_ = limiter.AppliedAttempts.Should().HaveCount(2);
		_ = limiter.FailedAttempts.Should().ContainSingle().Which.Should().BeSameAs(limiter.AppliedAttempts[1]);
		_ = limiter.RespondedAttempts.Should().ContainSingle().Which.Should().BeSameAs(limiter.AppliedAttempts[0]);
	}

	[Fact]
	public async Task AnAttemptThatFailedInTransit_ReachesOnSendFailedWithTheInstanceItWasAppliedWith()
	{
		var limiter = new RecordingRateLimiter();
		var stub = new RateLimitStub((_, _) => throw new HttpRequestException("connection reset"), HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromSeconds(30)), () => stub);

		var act = () => http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		_ = await act.Should().ThrowAsync<HttpRequestException>();
		_ = limiter.AppliedAttempts.Should().HaveCount(2);
		_ = limiter.FailedAttempts.Should().ContainSingle().Which.Should().BeSameAs(limiter.AppliedAttempts[1]);
		_ = limiter.RespondedAttempts.Should().ContainSingle().Which.Should().BeSameAs(limiter.AppliedAttempts[0]);
	}

	[Fact]
	public async Task OnlyTheTokenRequest_IsMarkedAsATokenRequest()
	{
		var limiter = new RecordingRateLimiter();
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromSeconds(30)), () => stub);

		using var response = await http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		_ = limiter.AppliedAttempts.Select(attempt => (attempt.RequestUri!.AbsolutePath, attempt.IsTokenRequest))
			.Should().Equal(("/auth/token", true), ("/api/Tickets", false));
	}

	[Fact]
	public async Task AHandlerBuiltAsTheTokenHandler_MarksEveryAttemptAsATokenRequest_WhateverTheUri()
	{
		var limiter = new RecordingRateLimiter();
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.OK);
		using var handler = new RateLimitHandler(limiter, TimeSpan.FromSeconds(30), isTokenRequest: true) { InnerHandler = stub };
		using var invoker = new HttpMessageInvoker(handler, disposeHandler: false);
		using var request = new HttpRequestMessage(HttpMethod.Get, "https://example.halopsa.com/api/Tickets");

		using var response = await invoker.SendAsync(request, TestContext.Current.CancellationToken);

		_ = limiter.AppliedAttempts.Should().ContainSingle().Which.IsTokenRequest.Should().BeTrue();
	}

	[Fact]
	public async Task AHandlerBuiltAsTheMainHandler_DoesNotMarkATokenUriAsATokenRequest()
	{
		var limiter = new RecordingRateLimiter();
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.OK);
		using var handler = new RateLimitHandler(limiter, TimeSpan.FromSeconds(30), isTokenRequest: false) { InnerHandler = stub };
		using var invoker = new HttpMessageInvoker(handler, disposeHandler: false);
		using var request = new HttpRequestMessage(HttpMethod.Post, "https://example.halopsa.com/auth/token");

		using var response = await invoker.SendAsync(request, TestContext.Current.CancellationToken);

		_ = limiter.AppliedAttempts.Should().ContainSingle().Which.IsTokenRequest.Should().BeFalse();
	}

	[Fact]
	public async Task AnApiRequestToAnAuthPath_ThroughTheMainClient_IsNotMarkedAsATokenRequest()
	{
		var limiter = new RecordingRateLimiter();
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromSeconds(30)), () => stub);

		using var response = await http.GetAsync("/auth/info", TestContext.Current.CancellationToken);

		_ = limiter.AppliedAttempts.Select(attempt => (attempt.RequestUri!.AbsolutePath, attempt.IsTokenRequest))
			.Should().Equal(("/auth/info", false));
	}

	[Fact]
	public async Task AnAttempt_CarriesTheMethodAndUriOfTheRequestSent()
	{
		var limiter = new RecordingRateLimiter();
		var stub = new RateLimitStub(Statuses(HttpStatusCode.OK), HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromSeconds(30)), () => stub);
		using var content = new StringContent("{}");

		using var response = await http.PostAsync("/api/Tickets?count=5", content, TestContext.Current.CancellationToken);

		var tokenAttempt = limiter.AppliedAttempts[0];
		_ = tokenAttempt.Method.Should().Be(HttpMethod.Post);
		_ = tokenAttempt.RequestUri.Should().Be(new Uri("https://example.halopsa.com/auth/token"));
		var apiAttempt = limiter.AppliedAttempts[1];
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



	private static async Task<RateLimitResponse> SendAndGetResponseViewAsync(HttpStatusCode status, RetryConditionHeaderValue? retryAfter)
	{
		var limiter = new RecordingRateLimiter();
		var stub = new RateLimitStub((_, _) =>
		{
			var response = new HttpResponseMessage(status) { Content = new StringContent("{}") };
			response.Headers.RetryAfter = retryAfter;
			return Task.FromResult(response);
		}, HttpStatusCode.OK);
		using var http = DefaultHttpClientFactory.Create(CreateOptions(limiter, maxRetryAttempts: 0, TimeSpan.FromSeconds(30)), () => stub);

		using var response = await http.GetAsync("/api/Tickets", TestContext.Current.CancellationToken);

		return limiter.ResponseViews[^1];
	}
}
