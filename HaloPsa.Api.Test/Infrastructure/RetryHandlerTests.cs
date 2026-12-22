using AwesomeAssertions;
using HaloPsa.Api.Exceptions;
using HaloPsa.Api.Infrastructure;
using HaloPsa.Api.Models.Tickets;
using System.Net;
using System.Text;

namespace HaloPsa.Api.Test.Infrastructure;

public class RetryHandlerTests
{
	private static SequencingHandler CreateBusyStub()
		=> new(HttpStatusCode.ServiceUnavailable, HttpStatusCode.ServiceUnavailable, CreateBusyResponse());

	private static HttpResponseMessage CreateBusyResponse()
	{
		var response = new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
		{
			Content = new StringContent("{\"error\":\"busy\"}", Encoding.UTF8, "application/json")
		};
		response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(120));
		return response;
	}

	private const string _url = "https://example.invalid/api/Tickets";

	[Fact]
	public Task Post_IsNotRetriedOnAServerError()
		=> AssertAttemptsAsync(HttpMethod.Post, HttpStatusCode.ServiceUnavailable, expectedCalls: 1, expectedStatus: HttpStatusCode.ServiceUnavailable);

	[Fact]
	public Task Post_IsNotRetriedOnARequestTimeoutStatus()
		=> AssertAttemptsAsync(HttpMethod.Post, HttpStatusCode.RequestTimeout, expectedCalls: 1, expectedStatus: HttpStatusCode.RequestTimeout);

	[Fact]
	public async Task Post_IsNotRetriedOnATransportError()
	{
		var stub = new SequencingHandler(new HttpRequestException("connection reset"), HttpStatusCode.OK);

		var act = () => SendThroughRetryHandlerAsync(stub, HttpMethod.Post, TestContext.Current.CancellationToken);

		_ = await act.Should().ThrowAsync<HttpRequestException>();
		_ = stub.CallCount.Should().Be(1);
	}

	[Fact]
	public Task Get_IsNotRetriedOnTooManyRequests()
		=> AssertAttemptsAsync(HttpMethod.Get, HttpStatusCode.TooManyRequests, expectedCalls: 1, expectedStatus: HttpStatusCode.TooManyRequests);

	[Fact]
	public Task Post_IsNotRetriedOnTooManyRequests()
		=> AssertAttemptsAsync(HttpMethod.Post, HttpStatusCode.TooManyRequests, expectedCalls: 1, expectedStatus: HttpStatusCode.TooManyRequests);

	[Fact]
	public async Task FinalFailure_ReturnsTheLastResponseWithItsHeadersAndBody()
	{
		var stub = CreateBusyStub();

		using var response = await SendThroughRetryHandlerAsync(stub, HttpMethod.Get, TestContext.Current.CancellationToken);

		_ = stub.CallCount.Should().Be(3);
		_ = response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
		_ = response.Headers.RetryAfter!.Delta.Should().Be(TimeSpan.FromSeconds(120));
		_ = (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Be("{\"error\":\"busy\"}");
	}

	[Fact]
	public async Task RequestNotSent_IsNotRetried()
	{
		var stub = new SequencingHandler(new HaloRequestNotSentException("busy"), HttpStatusCode.OK);

		var act = () => SendThroughRetryHandlerAsync(stub, HttpMethod.Get, TestContext.Current.CancellationToken);

		_ = await act.Should().ThrowAsync<HaloRequestNotSentException>();
		_ = stub.CallCount.Should().Be(1);
	}

	[Fact]
	public Task WithoutALimiter_Get_IsRetriedOnTooManyRequests()
		=> AssertAttemptsAsync(HttpMethod.Get, HttpStatusCode.TooManyRequests, expectedCalls: 2, expectedStatus: HttpStatusCode.OK, hasRateLimiter: false);

	[Fact]
	public Task WithoutALimiter_Post_IsRetriedOnTooManyRequests()
		=> AssertAttemptsAsync(HttpMethod.Post, HttpStatusCode.TooManyRequests, expectedCalls: 2, expectedStatus: HttpStatusCode.OK, hasRateLimiter: false);

	[Fact]
	public Task WithoutALimiter_Post_IsNotRetriedOnAServerError()
		=> AssertAttemptsAsync(HttpMethod.Post, HttpStatusCode.ServiceUnavailable, expectedCalls: 1, expectedStatus: HttpStatusCode.ServiceUnavailable, hasRateLimiter: false);

	[Fact]
	public async Task WithoutALimiter_Post_RetriedOnTooManyRequests_ResendsTheSameBody()
	{
		var stub = new SequencingHandler(HttpStatusCode.TooManyRequests, HttpStatusCode.OK)
		{
			ResponseBody = """{"id":901,"summary":"S","status_id":1,"client_id":801,"user_id":802}"""
		};
		using var handler = CreateRetryHandler(stub, hasRateLimiter: false);
		using var httpClient = new HttpClient(handler, disposeHandler: false) { BaseAddress = new Uri("https://example.invalid") };
		var psa = new PsaApi(httpClient, readOnly: false);

		var response = await psa.Tickets.CreateAsync(new CreateTicketRequest { Summary = "S", ClientId = 801, UserId = 802 }, TestContext.Current.CancellationToken);

		_ = stub.CallCount.Should().Be(2);
		_ = stub.RequestBodies[0].Should().Contain("\"client_id\":801");
		_ = stub.RequestBodies[1].Should().Be(stub.RequestBodies[0]);
		_ = response.TicketId.Should().Be(901);
	}

	[Fact]
	public async Task WithoutALimiter_FinalFailure_ReturnsABareResponseWithoutTheLastHeadersOrBody()
	{
		var stub = CreateBusyStub();

		using var response = await SendThroughRetryHandlerAsync(stub, HttpMethod.Get, TestContext.Current.CancellationToken, hasRateLimiter: false);

		_ = stub.CallCount.Should().Be(3);
		_ = response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
		_ = response.ReasonPhrase.Should().Be("Failed after 3 attempts");
		_ = response.Headers.RetryAfter.Should().BeNull();
		_ = (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().BeEmpty();
	}

	[Fact]
	public async Task WithoutALimiter_Post_RetriedOnTooManyRequestsThenAnotherError_IsNotLoggedAsASuccess()
	{
		var stub = new SequencingHandler(HttpStatusCode.TooManyRequests, HttpStatusCode.InternalServerError);
		var logger = new ListLogger();

		using var response = await SendThroughRetryHandlerAsync(stub, HttpMethod.Post, TestContext.Current.CancellationToken, logger, hasRateLimiter: false);

		_ = response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
		_ = logger.Messages.Should().NotContain(message => message.Contains("succeeded", StringComparison.Ordinal));
	}

	[Fact]
	public async Task WithoutALimiter_Post_RetriedOnTooManyRequestsThenOk_IsLoggedAsASuccessOnTheSecondAttempt()
	{
		var stub = new SequencingHandler(HttpStatusCode.TooManyRequests, HttpStatusCode.OK);
		var logger = new ListLogger();

		using var response = await SendThroughRetryHandlerAsync(stub, HttpMethod.Post, TestContext.Current.CancellationToken, logger, hasRateLimiter: false);

		_ = logger.Messages.Should().ContainSingle(message => message.Contains("succeeded on attempt 2", StringComparison.Ordinal));
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task RetriesExhausted_LogsOneDebugEntryWithTheAttemptsMethodUriAndStatus(bool hasRateLimiter)
	{
		var stub = new SequencingHandler(HttpStatusCode.ServiceUnavailable, HttpStatusCode.ServiceUnavailable, HttpStatusCode.ServiceUnavailable);
		var logger = new ListLogger();

		using var response = await SendThroughRetryHandlerAsync(stub, HttpMethod.Get, TestContext.Current.CancellationToken, logger, hasRateLimiter);

		_ = stub.CallCount.Should().Be(3);
		_ = logger.Messages.Should().ContainSingle(message => message.Contains("failed after", StringComparison.Ordinal))
			.Which.Should().Be($"Debug: HTTP request failed after 3 attempts for GET {_url} with status ServiceUnavailable");
	}

	[Fact]
	public Task Get_IsStillRetriedOnAServerError()
		=> AssertAttemptsAsync(HttpMethod.Get, HttpStatusCode.ServiceUnavailable, expectedCalls: 2, expectedStatus: HttpStatusCode.OK);

	[Fact]
	public Task Delete_IsStillRetriedOnAServerError()
		=> AssertAttemptsAsync(HttpMethod.Delete, HttpStatusCode.ServiceUnavailable, expectedCalls: 2, expectedStatus: HttpStatusCode.OK);

	[Fact]
	public async Task NoRequestIsRetriedOnceTheCallersTokenIsCancelled()
	{
		var stub = new SequencingHandler(new TaskCanceledException("cancelled"), HttpStatusCode.OK);

		var act = () => SendThroughRetryHandlerAsync(stub, HttpMethod.Get, new CancellationToken(canceled: true));

		_ = await act.Should().ThrowAsync<TaskCanceledException>();
		_ = stub.CallCount.Should().Be(1);
	}

	[Fact]
	public async Task WithoutALimiter_TooManyRequests_WaitsForItsRetryAfter()
	{
		var stub = new SequencingHandler(TooManyRequests(TimeSpan.FromSeconds(1)), HttpStatusCode.OK);
		using var handler = CreateRetryHandler(stub, maxRetryDelay: TimeSpan.FromSeconds(10));
		var stopwatch = System.Diagnostics.Stopwatch.StartNew();

		using var response = await SendOnceThroughAsync(handler, HttpMethod.Get, TestContext.Current.CancellationToken);

		_ = response.StatusCode.Should().Be(HttpStatusCode.OK);
		_ = stub.CallCount.Should().Be(2);
		_ = stopwatch.Elapsed.Should().BeGreaterThanOrEqualTo(TimeSpan.FromMilliseconds(900), "the back-off alone is one millisecond");
	}

	[Fact]
	public async Task WithoutALimiter_TooManyRequests_RetryAfterIsCappedAtTheMaximumRetryDelay()
	{
		var stub = new SequencingHandler(TooManyRequests(TimeSpan.FromMinutes(10)), HttpStatusCode.OK);
		using var handler = CreateRetryHandler(stub, maxRetryDelay: TimeSpan.FromMilliseconds(50));
		var stopwatch = System.Diagnostics.Stopwatch.StartNew();

		using var response = await SendOnceThroughAsync(handler, HttpMethod.Get, TestContext.Current.CancellationToken);

		_ = response.StatusCode.Should().Be(HttpStatusCode.OK);
		_ = stub.CallCount.Should().Be(2);
		_ = stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(10));
	}

	[Theory]
	[InlineData(3, 3)]
	[InlineData(30, 20)]
	[InlineData(0, 0)]
	public void DelayBefore_ARetryAfter_IsUsedUpToTheMaximumRetryDelay(int retryAfterSeconds, int expectedSeconds)
	{
		using var handler = CreateRetryHandler(new SequencingHandler(), maxRetryDelay: TimeSpan.FromSeconds(20));

		_ = handler.DelayBefore(2, TimeSpan.FromSeconds(retryAfterSeconds)).Should().Be(TimeSpan.FromSeconds(expectedSeconds));
	}

	[Fact]
	public void DelayBefore_NoRetryAfter_IsTheBackOff()
	{
		using var handler = new RetryHandler(3, TimeSpan.FromSeconds(1), useExponentialBackoff: true, TimeSpan.FromSeconds(30), hasRateLimiter: false, logger: null);

		_ = handler.DelayBefore(2, null).Should().Be(TimeSpan.FromSeconds(4));
	}

	[Fact]
	public void ReadTooManyRequestsRetryAfter_DeltaSeconds()
	{
		using var response = TooManyRequests(TimeSpan.FromSeconds(7));

		_ = RetryHandler.ReadTooManyRequestsRetryAfter(response, DateTimeOffset.UtcNow).Should().Be(TimeSpan.FromSeconds(7));
	}

	[Fact]
	public void ReadTooManyRequestsRetryAfter_HttpDate_IsTheTimeLeft()
	{
		var now = new DateTimeOffset(2026, 12, 22, 9, 0, 0, TimeSpan.Zero);
		using var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
		response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(now.AddSeconds(45));

		_ = RetryHandler.ReadTooManyRequestsRetryAfter(response, now).Should().Be(TimeSpan.FromSeconds(45));
	}

	[Fact]
	public void ReadTooManyRequestsRetryAfter_HttpDateInThePast_IsZero()
	{
		var now = new DateTimeOffset(2026, 12, 22, 9, 0, 0, TimeSpan.Zero);
		using var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
		response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(now.AddSeconds(-45));

		_ = RetryHandler.ReadTooManyRequestsRetryAfter(response, now).Should().Be(TimeSpan.Zero);
	}

	[Fact]
	public void ReadTooManyRequestsRetryAfter_NoHeader_IsNull()
	{
		using var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);

		_ = RetryHandler.ReadTooManyRequestsRetryAfter(response, DateTimeOffset.UtcNow).Should().BeNull();
	}

	[Fact]
	public void ReadTooManyRequestsRetryAfter_AnotherStatus_IsNull()
	{
		using var response = CreateBusyResponse();

		_ = RetryHandler.ReadTooManyRequestsRetryAfter(response, DateTimeOffset.UtcNow).Should().BeNull("a 503 keeps the back-off");
	}

	private static HttpResponseMessage TooManyRequests(TimeSpan retryAfter)
	{
		var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
		response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(retryAfter);
		return response;
	}

	private static RetryHandler CreateRetryHandler(SequencingHandler stub, TimeSpan maxRetryDelay)
		=> new(
			maxRetryAttempts: 2,
			retryDelay: TimeSpan.FromMilliseconds(1),
			useExponentialBackoff: false,
			maxRetryDelay: maxRetryDelay,
			hasRateLimiter: false,
			logger: null)
		{
			InnerHandler = stub
		};

	private static async Task<HttpResponseMessage> SendOnceThroughAsync(RetryHandler handler, HttpMethod method, CancellationToken cancellationToken)
	{
		using var invoker = new HttpMessageInvoker(handler, disposeHandler: false);
		using var request = new HttpRequestMessage(method, _url);

		return await invoker.SendAsync(request, cancellationToken);
	}

	private static async Task AssertAttemptsAsync(HttpMethod method, HttpStatusCode firstOutcome, int expectedCalls, HttpStatusCode expectedStatus, bool hasRateLimiter = true)
	{
		var stub = new SequencingHandler(firstOutcome, HttpStatusCode.OK);

		using var response = await SendThroughRetryHandlerAsync(stub, method, TestContext.Current.CancellationToken, hasRateLimiter: hasRateLimiter);

		_ = stub.CallCount.Should().Be(expectedCalls);
		_ = response.StatusCode.Should().Be(expectedStatus);
	}

	private static RetryHandler CreateRetryHandler(SequencingHandler stub, Microsoft.Extensions.Logging.ILogger? logger = null, bool hasRateLimiter = true)
		=> new(
			maxRetryAttempts: 2,
			retryDelay: TimeSpan.FromMilliseconds(1),
			useExponentialBackoff: false,
			maxRetryDelay: TimeSpan.FromMilliseconds(1),
			hasRateLimiter: hasRateLimiter,
			logger: logger)
		{
			InnerHandler = stub
		};

	private static async Task<HttpResponseMessage> SendThroughRetryHandlerAsync(SequencingHandler stub, HttpMethod method, CancellationToken cancellationToken, Microsoft.Extensions.Logging.ILogger? logger = null, bool hasRateLimiter = true)
	{
		using var handler = CreateRetryHandler(stub, logger, hasRateLimiter);
		using var invoker = new HttpMessageInvoker(handler, disposeHandler: false);
		using var request = new HttpRequestMessage(method, _url);

		return await invoker.SendAsync(request, cancellationToken);
	}

	private sealed class SequencingHandler(params object[] outcomes) : HttpMessageHandler
	{
		private readonly Queue<object> _outcomes = new(outcomes);

		public int CallCount { get; private set; }

		public List<string?> RequestBodies { get; } = [];

		public string? ResponseBody { get; init; }

		protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			CallCount++;
			RequestBodies.Add(request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));

			var outcome = _outcomes.Dequeue();

			if (outcome is Exception exception)
			{
				throw exception;
			}

			if (outcome is HttpResponseMessage prepared)
			{
				return prepared;
			}

			var response = new HttpResponseMessage((HttpStatusCode)outcome);

			if (ResponseBody is not null)
			{
				response.Content = new StringContent(ResponseBody, Encoding.UTF8, "application/json");
			}

			return response;
		}
	}
}
