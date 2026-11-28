using AwesomeAssertions;
using HaloPsa.Api.RateLimiting;

namespace HaloPsa.Api.Test.Infrastructure;

/// <summary>
/// An <see cref="IRateLimiter"/> that takes a permit when <see cref="ApplyRateLimitingAsync"/> returns and releases one in each callback,
/// like a limiter bounding the requests in flight
/// </summary>
internal sealed class PermitCountingRateLimiter : IRateLimiter
{
	private readonly Lock _lock = new();
	private int _applyCalls;
	private int _ownCancellations;
	private int _heldPermits;
	private int _lowestHeldPermits;
	private int _responseCalls;
	private int _sendFailedCalls;

	/// <summary>
	/// How long a request waits for a slot; the wait ends early when the caller cancels
	/// </summary>
	public TimeSpan DelayBeforeSlot { get; init; } = TimeSpan.Zero;

	/// <summary>
	/// The absolute path whose first <see cref="OwnCancellationCount"/> applies throw the limiter's own <see cref="TaskCanceledException"/>
	/// </summary>
	public string? OwnCancellationPath { get; init; }

	/// <summary>
	/// How many applies for <see cref="OwnCancellationPath"/> throw the limiter's own cancellation
	/// </summary>
	public int OwnCancellationCount { get; init; }

	public int ApplyCalls => Read(ref _applyCalls);

	public int HeldPermits => Read(ref _heldPermits);

	public int LowestHeldPermits => Read(ref _lowestHeldPermits);

	public int ResponseCalls => Read(ref _responseCalls);

	public int SendFailedCalls => Read(ref _sendFailedCalls);

	/// <summary>
	/// Asserts the callback counts and that every permit taken was given back
	/// </summary>
	public void AssertCalls(int applyCalls, int responseCalls, int sendFailedCalls)
	{
		_ = ApplyCalls.Should().Be(applyCalls);
		_ = ResponseCalls.Should().Be(responseCalls);
		_ = SendFailedCalls.Should().Be(sendFailedCalls);
		_ = LowestHeldPermits.Should().Be(0);
		_ = HeldPermits.Should().Be(0);
	}

	public async Task ApplyRateLimitingAsync(RateLimitAttempt attempt, CancellationToken cancellationToken)
	{
		if (DelayBeforeSlot > TimeSpan.Zero)
		{
			await Task.Delay(DelayBeforeSlot, cancellationToken).ConfigureAwait(false);
		}

		lock (_lock)
		{
			_applyCalls++;

			if (attempt.RequestUri!.AbsolutePath == OwnCancellationPath && _ownCancellations < OwnCancellationCount)
			{
				_ownCancellations++;
				throw new TaskCanceledException("The limiter's own wait for a slot ran out.");
			}

			_heldPermits++;
		}
	}

	public void OnResponse(RateLimitAttempt attempt, RateLimitResponse response)
	{
		ArgumentNullException.ThrowIfNull(attempt);
		ArgumentNullException.ThrowIfNull(response);

		lock (_lock)
		{
			_responseCalls++;
			ReleasePermit();
		}
	}

	public void OnSendFailed(RateLimitAttempt attempt, Exception exception)
	{
		ArgumentNullException.ThrowIfNull(attempt);
		ArgumentNullException.ThrowIfNull(exception);

		lock (_lock)
		{
			_sendFailedCalls++;
			ReleasePermit();
		}
	}

	private void ReleasePermit()
	{
		_heldPermits--;
		_lowestHeldPermits = Math.Min(_lowestHeldPermits, _heldPermits);
	}

	private int Read(ref int field)
	{
		lock (_lock)
		{
			return field;
		}
	}
}
