using HaloPsa.Api.Exceptions;
using HaloPsa.Api.Infrastructure;
using HaloPsa.Api.Interfaces;
using Refit;

namespace HaloPsa.Api;

/// <summary>
/// Implementation of PSA API module
/// </summary>
internal sealed class PsaApi(HttpClient _httpClient, bool? readOnly = null, PagingOptions? pagingOptions = null, int? reportRowCap = null) : IPsaApi
{
	private static readonly RefitSettings _refitSettings = CreateRefitSettings();

	public TicketsApiWrapper Tickets { get; } = new Lazy<TicketsApiWrapper>(() => new TicketsApiWrapper(RestService.For<ITicketsRefitApi>(_httpClient, _refitSettings), pagingOptions ?? PagingOptions.Default, readOnly)).Value;
	public TicketTypesApiWrapper TicketTypes { get; } = new Lazy<TicketTypesApiWrapper>(() => new TicketTypesApiWrapper(RestService.For<ITicketTypesRefitApi>(_httpClient, _refitSettings))).Value;
	public UsersApiWrapper Users { get; } = new Lazy<UsersApiWrapper>(() => new UsersApiWrapper(RestService.For<IUsersRefitApi>(_httpClient, _refitSettings), pagingOptions ?? PagingOptions.Default)).Value;
	public ClientsApiWrapper Clients { get; } = new Lazy<ClientsApiWrapper>(() => new ClientsApiWrapper(RestService.For<IClientsRefitApi>(_httpClient, _refitSettings), pagingOptions ?? PagingOptions.Default)).Value;
	public AssetsApiWrapper Assets { get; } = new Lazy<AssetsApiWrapper>(() => new AssetsApiWrapper(RestService.For<IAssetsRefitApi>(_httpClient, _refitSettings), pagingOptions ?? PagingOptions.Default)).Value;
	public ProjectsApiWrapper Projects { get; } = new Lazy<ProjectsApiWrapper>(() => new ProjectsApiWrapper(RestService.For<IProjectsRefitApi>(_httpClient, _refitSettings), pagingOptions ?? PagingOptions.Default)).Value;
	public StatusesApiWrapper Statuses { get; } = new Lazy<StatusesApiWrapper>(() => new StatusesApiWrapper(RestService.For<IStatusesRefitApi>(_httpClient, _refitSettings))).Value;
	public PrioritiesApiWrapper Priorities { get; } = new PrioritiesApiWrapper(RestService.For<IPrioritiesRefitApi>(_httpClient, _refitSettings));
	public TeamsApiWrapper Teams { get; } = new Lazy<TeamsApiWrapper>(() => new TeamsApiWrapper(RestService.For<ITeamsRefitApi>(_httpClient, _refitSettings))).Value;
	public CategoriesApiWrapper Categories { get; } = new Lazy<CategoriesApiWrapper>(() => new CategoriesApiWrapper(RestService.For<ICategoriesRefitApi>(_httpClient, _refitSettings))).Value;
	public ActionsApiWrapper Actions { get; } = new ActionsApiWrapper(RestService.For<IActionsRefitApi>(_httpClient, _refitSettings));
	public SitesApiWrapper Sites { get; } = new Lazy<SitesApiWrapper>(() => new SitesApiWrapper(RestService.For<ISitesRefitApi>(_httpClient, _refitSettings), pagingOptions ?? PagingOptions.Default)).Value;
	public ReportsApiWrapper Reports { get; } = new Lazy<ReportsApiWrapper>(() => new ReportsApiWrapper(RestService.For<IReportsRefitApi>(_httpClient, _refitSettings), reportRowCap ?? ReportsApiWrapper.DefaultRowCap)).Value;
	public ClientContractsApiWrapper ClientContracts { get; } = new Lazy<ClientContractsApiWrapper>(() => new ClientContractsApiWrapper(RestService.For<IClientContractsRefitApi>(_httpClient, _refitSettings), pagingOptions ?? PagingOptions.Default)).Value;
	public CustomTablesApiWrapper CustomTables { get; } = new Lazy<CustomTablesApiWrapper>(() => new CustomTablesApiWrapper(RestService.For<ICustomTablesRefitApi>(_httpClient, _refitSettings))).Value;
	public AgentsApiWrapper Agents { get; } = new AgentsApiWrapper(RestService.For<IAgentsRefitApi>(_httpClient, _refitSettings), pagingOptions ?? PagingOptions.Default);
	public LookupsApiWrapper Lookups { get; } = new LookupsApiWrapper(RestService.For<ILookupsRefitApi>(_httpClient, _refitSettings));
	public FeedbackApiWrapper Feedback { get; } = new FeedbackApiWrapper(RestService.For<IFeedbackRefitApi>(_httpClient, _refitSettings));

	private static RefitSettings CreateRefitSettings()
	{
		var settings = new RefitSettings
		{
			ExceptionFactory = ConvertApiExceptionToHaloApiException
		};

		// A rate limiter's give-up reaches the caller as it is thrown; every other transport failure keeps Refit's default
		var defaultTransportExceptionFactory = settings.TransportExceptionFactory;
		settings.TransportExceptionFactory = (request, exception, cancellationToken)
			=> exception is HaloRequestNotSentException
				? exception
				: defaultTransportExceptionFactory(request, exception, cancellationToken);

		return settings;
	}

	/// <summary>
	/// Converts Refit ApiExceptions to appropriate HaloApiExceptions
	/// </summary>
	/// <param name="httpResponseMessage">The HTTP response message</param>
	/// <returns>The appropriate HaloApiException or null if no exception should be thrown</returns>
	private static async ValueTask<Exception?> ConvertApiExceptionToHaloApiException(HttpResponseMessage httpResponseMessage)
	{
		if (httpResponseMessage.IsSuccessStatusCode)
		{
			return null;
		}

		var statusCode = (int)httpResponseMessage.StatusCode;
		var requestUrl = httpResponseMessage.RequestMessage?.RequestUri?.ToString();
		var requestMethod = httpResponseMessage.RequestMessage?.Method.Method;

		var content = await httpResponseMessage.Content.ReadAsStringAsync();
		var (details, validationErrors) = ApiErrorParser.ParseJsonContent(content);
		var message = ApiErrorParser.ReadStringBodyMessage(content)
			?? httpResponseMessage.ReasonPhrase
			?? $"API request failed with status {statusCode}";

		var errorContext = new HaloApiErrorContext
		{
			StatusCode = statusCode,
			Details = details,
			RequestUrl = requestUrl,
			RequestMethod = requestMethod
		};

		return ApiErrorParser.CreateExceptionForStatusCode(
			statusCode, message, validationErrors,
			requestUrl, httpResponseMessage.Headers, errorContext);
	}
}
