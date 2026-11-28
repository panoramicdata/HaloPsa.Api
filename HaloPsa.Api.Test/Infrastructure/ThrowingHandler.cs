namespace HaloPsa.Api.Test.Infrastructure;

/// <summary>
/// A handler that throws the given exception for every request
/// </summary>
internal sealed class ThrowingHandler(Exception exception) : HttpMessageHandler
{
	protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(request);
		cancellationToken.ThrowIfCancellationRequested();
		throw exception;
	}
}
