using System.Net;

namespace HaloPsa.Api.Test.Infrastructure;

/// <summary>
/// A body that takes <see cref="BodyDelay"/> to be written, honouring cancellation, and records its disposal
/// </summary>
internal sealed class RecordingContent : HttpContent
{
	public TimeSpan BodyDelay { get; init; } = TimeSpan.Zero;

	public bool IsDisposed { get; private set; }

	protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
		=> SerializeToStreamAsync(stream, context, CancellationToken.None);

	protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context, CancellationToken cancellationToken)
	{
		_ = context;
		if (BodyDelay > TimeSpan.Zero)
		{
			await Task.Delay(BodyDelay, cancellationToken).ConfigureAwait(false);
		}

		await stream.WriteAsync("{}"u8.ToArray(), cancellationToken).ConfigureAwait(false);
	}

	protected override bool TryComputeLength(out long length)
	{
		length = -1;
		return false;
	}

	protected override void Dispose(bool disposing)
	{
		IsDisposed = true;
		base.Dispose(disposing);
	}
}
