using AwesomeAssertions;
using HaloPsa.Api.Infrastructure;
using HaloPsa.Api.Interfaces;
using HaloPsa.Api.Models.Users;
using Refit;

namespace HaloPsa.Api.Test.Infrastructure;

/// <summary>
/// Covers how <see cref="User"/> is read from Halo's response and the query parameter names <see cref="UserFilter"/>
/// puts on the wire. These tests build the real Refit client over a capturing handler, so they need no network and
/// no credentials.
/// </summary>
public class UsersApiWrapperTests
{
	private const string Jane = """
		{"id":42,"name":"Jane Smith","emailaddress":"","site_name":"Head Office","department":"Sales","client_id":21,"client_name":"Example Ltd",
		 "site_id":3.0,"login":"jane.smith@example.com","firstname":"Jane","surname":"Smith","email2":"jane@example.org","email3":null,"linked_agent_id":-1}
		""";

	private static UsersApiWrapper CreateWrapper(CapturingHandler handler)
		=> new(CreateClient(handler), PagingOptions.Default);

	private static IUsersRefitApi CreateClient(CapturingHandler handler)
		=> RestService.For<IUsersRefitApi>(handler.CreateClient());

	[Fact]
	public async Task GetByIdAsync_ReadsTheExistingFields()
	{
		var wrapper = CreateWrapper(new CapturingHandler(Jane));

		var user = await wrapper.GetByIdAsync(42, CancellationToken.None);

		_ = user.Id.Should().Be(42);
		_ = user.Name.Should().Be("Jane Smith");
		_ = user.Site.Should().Be("Head Office");
		_ = user.Department.Should().Be("Sales");
		_ = user.ClientId.Should().Be(21);
		_ = user.ClientName.Should().Be("Example Ltd");
	}

	[Fact]
	public async Task GetByIdAsync_ReadsTheKeysHalosUsersSchemaDefines()
	{
		var wrapper = CreateWrapper(new CapturingHandler(
			"""{"id":42,"name":"Jane Smith","site_name":"Head Office","phonenumber":"020 7946 0000","mobilenumber":"07700 900123","isimportantcontact":true}"""));

		var user = await wrapper.GetByIdAsync(42, CancellationToken.None);

		_ = user.Site.Should().Be("Head Office");
		_ = user.Telephone.Should().Be("020 7946 0000");
		_ = user.Mobile.Should().Be("07700 900123");
		_ = user.IsImportantUser.Should().BeTrue();
	}

	[Fact]
	public async Task GetByIdAsync_ReadsLoginNamesAndExtraAddresses()
	{
		var wrapper = CreateWrapper(new CapturingHandler(Jane));

		var user = await wrapper.GetByIdAsync(42, CancellationToken.None);

		_ = user.Login.Should().Be("jane.smith@example.com");
		_ = user.FirstName.Should().Be("Jane");
		_ = user.Surname.Should().Be("Smith");
		_ = user.EmailAddress.Should().Be("");
		_ = user.EmailAddress2.Should().Be("jane@example.org");
		_ = user.EmailAddress3.Should().BeNull();
		_ = user.LinkedAgentId.Should().Be(-1);
	}

	[Fact]
	public async Task GetByIdAsync_WhenOptionalFieldsAreMissing_ReadsThemAsNull()
	{
		var wrapper = CreateWrapper(CapturingHandler.Returning("""{"id":43,"name":"No Login"}"""));

		var user = await wrapper.GetByIdAsync(43, CancellationToken.None);

		_ = user.Login.Should().BeNull();
		_ = user.FirstName.Should().BeNull();
		_ = user.Surname.Should().BeNull();
		_ = user.EmailAddress.Should().BeNull();
		_ = user.EmailAddress2.Should().BeNull();
		_ = user.EmailAddress3.Should().BeNull();
		_ = user.LinkedAgentId.Should().BeNull();
	}

	[Fact]
	public async Task Username_ReturnsLogin()
	{
		// Halo's Users record has no username field, so a stray one must not be read.
		var wrapper = CreateWrapper(new CapturingHandler(Jane.Replace("\"id\":42,", "\"id\":42,\"username\":\"ignored\",")));

		var user = await wrapper.GetByIdAsync(42, CancellationToken.None);

#pragma warning disable CS0618 // Username is obsolete on purpose
		_ = user.Username.Should().Be("jane.smith@example.com");
#pragma warning restore CS0618
	}

	[Fact]
	public async Task UserFilter_SendsHalosOwnParameterNames()
	{
		var handler = CapturingHandler.Returning("""{"users":[],"record_count":0}""");
		var wrapper = CreateWrapper(handler);
		var filter = new UserFilter
		{
			Paginate = true,
			PageNo = 2,
			PageSize = 50,
			Search = "jsmith",
			ClientId = 21,
			IncludeInactive = false,
			ExcludeAgents = true
		};

		_ = await wrapper.GetPageAsync(filter, CancellationToken.None);

		_ = handler.LastRequest.AbsolutePath.Should().Be("/api/Users");
		_ = handler.LastRequest.Query.Should().Be(
			"?search=jsmith&client_id=21&includeinactive=False&exclude_agents=True&pageinate=True&page_no=2&page_size=50");
	}

	[Fact]
	public async Task GetAllAsync_WithAFilter_ReadsEveryPage()
	{
		var handler = new CapturingHandler(request =>
			CapturingHandler.ParseQuery(request.RequestUri!)["page_no"] == "1"
				? $$"""{"users":[{{Jane}},{"id":43,"name":"No Login"}],"record_count":2}"""
				: """{"users":[],"record_count":0}""");
		var wrapper = CreateWrapper(handler);

		var users = await wrapper.GetAllAsync(new UserFilter { Search = "smith" }, CancellationToken.None);

		_ = users.Select(u => u.Id).Should().Equal(42, 43);
		_ = users[0].Login.Should().Be("jane.smith@example.com");
		_ = handler.Requests.Should().HaveCount(2);
	}

	[Fact]
	public async Task IsAgent_IsDerivedFromTheLinkedAgentId()
	{
		var linked = await CreateWrapper(CapturingHandler.Returning("""{"id":1,"name":"A","linked_agent_id":12,"isagent":false}""")).GetByIdAsync(1, CancellationToken.None);
		var unlinked = await CreateWrapper(CapturingHandler.Returning("""{"id":2,"name":"B","linked_agent_id":-1,"isagent":true}""")).GetByIdAsync(2, CancellationToken.None);

		_ = linked.IsAgent.Should().BeTrue();
		_ = unlinked.IsAgent.Should().BeFalse();
	}

	[Fact]
	public async Task GetAllAsync_ReadsToTheEmptyPageAndReturnsEveryUser()
	{
		var handler = new CapturingHandler(request =>
		{
			var pageNo = int.Parse(CapturingHandler.ParseQuery(request.RequestUri!)["page_no"]!);
			var count = pageNo switch { 1 => 100, 2 => 100, 3 => 20, _ => 0 };
			var users = Enumerable.Range(((pageNo - 1) * 100) + 1, count).Select(id => $$"""{"id":{{id}},"name":"U{{id}}"}""");
			return $$"""{"users":[{{string.Join(",", users)}}],"record_count":220}""";
		});

		var users = await CreateWrapper(handler).GetAllAsync(filter: null, CancellationToken.None);

		_ = users.Should().HaveCount(220);
		_ = handler.Requests.Select(r => r.Query).Should().Equal(
			"?pageinate=True&page_no=1&page_size=100",
			"?pageinate=True&page_no=2&page_size=100",
			"?pageinate=True&page_no=3&page_size=100",
			"?pageinate=True&page_no=4&page_size=100");
	}

	[Fact]
	public async Task GetAllAsync_KeepsTheCallersFilter_ButForcesPagination()
	{
		var handler = new CapturingHandler(request =>
			CapturingHandler.ParseQuery(request.RequestUri!)["page_no"] == "1"
				? """{"users":[{"id":1,"name":"A"}],"record_count":1}"""
				: """{"users":[],"record_count":1}""");

		var users = await CreateWrapper(handler).GetAllAsync(
			new UserFilter { Search = "a", PageSize = 10, Paginate = false, PageNo = 9 },
			CancellationToken.None);

		_ = users.Should().HaveCount(1);
		_ = handler.Requests.Select(r => r.Query).Should().Equal(
			"?search=a&pageinate=True&page_no=1&page_size=10",
			"?search=a&pageinate=True&page_no=2&page_size=10");
	}
}
