using AwesomeAssertions;
using HaloPsa.Api.Infrastructure;
using HaloPsa.Api.Interfaces;
using Refit;

namespace HaloPsa.Api.Test.Infrastructure;

/// <summary>
/// Covers reading survey feedback: one unpaged request, the fields a live Halo returned on 2026-12-21, and a response
/// that is not a list. Halo ignored paging there and returned every row, so there are no paging cases. No network and
/// no credentials.
/// </summary>
public class FeedbackApiWrapperTests
{
	private static FeedbackApiWrapper CreateWrapper(CapturingHandler handler)
		=> new(RestService.For<IFeedbackRefitApi>(handler.CreateClient()));

	[Fact]
	public async Task GetAllAsync_SendsOneRequestWithNoParameters()
	{
		var handler = CapturingHandler.Returning("[]");

		_ = await CreateWrapper(handler).GetAllAsync(CancellationToken.None);

		_ = handler.Requests.Should().ContainSingle().Which.PathAndQuery.Should().Be("/api/Feedback");
		_ = handler.Methods.Should().Equal(HttpMethod.Get);
	}

	[Fact]
	public async Task GetAllAsync_ReadsEveryRowWithItsFields()
	{
		var handler = CapturingHandler.Returning("""
			[{"id":1,"ticket_id":17,"score":1,"date":"2017-03-14T13:30:00","comment":"Quick fix","score_band":0,"feedback_faultid":0},
			 {"id":2,"ticket_id":18,"score":4,"date":"2017-03-15T09:00:00","comment":"","score_band":2,"feedback_faultid":31,"ip_address":"192.0.2.1"}]
			""");

		var feedback = await CreateWrapper(handler).GetAllAsync(CancellationToken.None);

		_ = feedback.Should().HaveCount(2);
		_ = feedback[0].Should().BeEquivalentTo(new
		{
			Id = 1,
			TicketId = 17,
			Score = 1,
			ScoreBand = 0,
			Date = new DateTime(2017, 3, 14, 13, 30, 0),
			Comment = "Quick fix",
			FeedbackTicketId = 0
		}, options => options.ExcludingMissingMembers());
		_ = feedback[1].FeedbackTicketId.Should().Be(31);
		_ = feedback[1].AdditionalProperties!["ip_address"].GetString().Should().Be("192.0.2.1");
	}

	[Fact]
	public async Task GetAllAsync_WhenThereIsNoFeedback_ReturnsAnEmptyList()
	{
		var handler = CapturingHandler.Returning("[]");

		var feedback = await CreateWrapper(handler).GetAllAsync(CancellationToken.None);

		_ = feedback.Should().BeEmpty();
	}

	[Fact]
	public async Task GetAllAsync_WhenHaloDoesNotReturnAList_ThrowsRatherThanReturnPartOfOne()
	{
		var handler = CapturingHandler.Returning("""{"feedback":[{"id":1}],"record_count":427}""");

		var act = () => CreateWrapper(handler).GetAllAsync(CancellationToken.None);

		_ = await act.Should().ThrowAsync<ApiException>().WithInnerException(typeof(System.Text.Json.JsonException));
	}
}
