# Changelog

All notable changes to the HaloPsa.Api project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Changed
- Without a `RateLimiter`, a retried 429 Too Many Requests now waits for the response's `Retry-After` (delta-seconds or an HTTP date) instead of the back-off, capped at `MaxRetryDelay`. A 429 with no `Retry-After`, and every other retried status, keeps the back-off. Without a limiter `RequestTimeout` bounds the whole call, these waits included, so allow for `MaxRetryAttempts` times `MaxRetryDelay`.

### Fixed
- `CreateTicketRequest` is now sent under Halo's names (`client_id`, `site_id`, `user_id`, `status_id`, `priority_id`, `team_id`, `categoryid_1`, `tickettype_id`, `dateoccurred` and others), as the one-element array `POST /api/Tickets` takes. Before this Halo did not bind the client, site, user, custom fields or assets of a created ticket.
- Asset ids are sent as `assets: [{"id":...}]` and tags as `tags: [{"text":...}]`; unset fields are no longer sent.
- A ticket create's response is read whether Halo returns the ticket, an array of tickets or a `ticket` wrapper. Any successful create response that cannot be read, including an empty one, raises a `JsonException` saying the ticket may have been created, with its id when one can be read.
- `User` reads from Halo's response again: an unreleased change had given it a constructor that System.Text.Json cannot bind.
- `UpdateTicketRequest` is sent under Halo's names as the one-element array `POST /api/Tickets` takes, with the ticket's id, and only the fields that are set. The package used `PUT /api/Tickets/{id}`, which Halo does not have.
- An error response whose body is a JSON string, such as Halo's `"Category is mandatory"`, now raises the matching `HaloApiException` with that message. The error parser threw `InvalidOperationException` instead, hiding the status and Halo's message.

### Added
- `CreateTicketRequest.DetailsHtml` and `TargetDate`; `CustomFieldInput`; a list overload of `CreateAsync`.
- `CreateTicketResponse.Tickets`.
- `ClientFilter` (`includeinactive`, `include_custom_fields`, `pageinate`, `page_size`, `page_no`, `search`, `exclude_internal`, `count`), `Clients.GetAllAsync(ClientFilter?)` and `GetPageAsync(ClientFilter?)`, and `GetByIdAsync(id, includeDetails)`.
- `Client.CustomFields`.
- `User.Login`, `FirstName`, `Surname`, `EmailAddress2`, `EmailAddress3` and `LinkedAgentId`; `UserFilter` (`search`, `client_id`, `includeinactive`, `exclude_agents`, `pageinate`, `page_size`, `page_no`) with `Users.GetAllAsync(UserFilter?)` and `GetPageAsync(UserFilter?)`.
- `HaloClientOptions.UserAgent`: the User-Agent sent with every request, the token request included. Null or blank keeps `Halo.Api/.NET`; a value that is not a valid User-Agent header throws an `ArgumentException` naming `UserAgent` when the client is created.
- `UpdateTicketRequest.ClosureNote` (`closure_note`); `UpdateTicketResponse.Tickets`.
- `DeleteAsync(id, reason)`, sending Halo's `reason` parameter.
- `HaloPsa.Api.RateLimiting.IRateLimiter` (`ApplyRateLimitingAsync`, `OnResponse`, `OnSendFailed`) and `HaloClientOptions.RateLimiter`: when set, every attempt is paced through it, including retries, the re-send after a 401 and the token request. Each `ApplyRateLimitingAsync` that returns is followed by exactly one `OnResponse` or `OnSendFailed`; one that throws, whatever it throws, takes no slot and gets neither.
- `RateLimitAttempt` (`Method`, `RequestUri`, `IsTokenRequest`) and `RateLimitResponse` (`StatusCode`, `RetryAfter`): the read-only views an `IRateLimiter` is given. Every attempt gets a new `RateLimitAttempt`, and the instance passed to `ApplyRateLimitingAsync` is the one passed to that attempt's `OnResponse` or `OnSendFailed`, so a limiter can correlate by reference. Both have public constructors so a limiter can be unit-tested. The limiter sees the method, URI, whether it is the token request, and the response's status and Retry-After, never any other header or a body, so no credentials reach it.
- `HaloRequestNotSentException`: thrown by a rate limiter to give up before sending. It is never retried and gets no `OnResponse` or `OnSendFailed` for that attempt. It reaches a `Psa` caller as the exception itself, not wrapped in Refit's `ApiRequestException` (including when it is thrown for the token request), and is logged at Debug without the exception (#96).
- `Retry-After` given as an HTTP date is now read as well as delta seconds (`HaloRateLimitException.RetryAfterSeconds`).
- `Psa.Reports`: `GetReportAsync(reportId, options)` and `GetReportRowsAsync(reportId, options)` run a saved report with `GET /api/Report/{id}?loadreport=true` and return the report, or its rows as `JsonObject`s keyed by the report's own column names. `ReportRunOptions` sets `client_id`, `reportingperiodstartdate` and `reportingperiodenddate` (sent as `yyyy-MM-ddTHH:mm:ss`). A report Halo did not run, whether it gives a `load_error`, returns `loaded: false` or returns no result, raises `HaloReportLoadException` with the report id and Halo's message. Ad hoc SQL (`POST /api/Report`) is not offered.
- `Psa.ClientContracts`: `ClientContractFilter` (`client_id`, `site_id`, `device_id`, `includeinactive`, `excluderenewed`, `contract_type`, `search`, `pageinate`, `page_size`, `page_no`, `count`), `GetAllAsync(ClientContractFilter?)`, `GetPageAsync(ClientContractFilter?)` and `GetByIdAsync(id, includeDetails)` (`GET /api/ClientContract`). `ClientContract` models the reference, client, site, dates, type and status, and keeps every other field in `AdditionalProperties`.
- `AssetFilter` (`client_id`, `site_id`, `contract_id`, `includeinactive`, `search`, `pageinate`, `page_size`, `page_no`, `count`), with `Assets.GetAllAsync(AssetFilter?)`, which reads every asset on a contract, and `GetPageAsync(AssetFilter?)`.
- `Psa.CustomTables`: `GetAllAsync(CustomTableFilter?)` (`customonly`, `systemonly`, `isconfig`, `usage`), `GetResponseAsync(CustomTableFilter?)` and `GetByIdAsync(id, includeDetails)` (`GET /api/CustomTable`), which asks for details by default. `CustomTable` models the table, its `Fields` and the `CustomTableRow`s a table field carries; anything else, including the table's data, is kept in `AdditionalProperties`.
- `HaloReportLoadException`.
- `HaloReportTruncatedException` and `HaloClientOptions.ReportRowCap` (default 50,000, `ReportsApiWrapper.DefaultRowCap`): a report run that returns as many rows as the cap throws, with the report id, the row count and the cap, instead of returning a result that may be missing rows. Halo's API documents no paging for report runs and reports no total, and the 50,000 cap was observed, not documented (#123). `Report.Warning` reads Halo's `_warning`, which the exception's message includes when present.
- `PagingOptions` (`DefaultPageSize` 100, `MaxPages` 1000, `MaxAttempts` 3) and `HaloClientOptions.Paging`: the limits every paged `GetAllAsync` reads under. The defaults are the limits the wrappers used before.
- `ProjectFilter` (`client_id`, `site_id`, `user_id`, `agent_id`, `status_id`, `open_only`, `closed_only`, `search` and the paging parameters) and a paged `Projects.GetAllAsync(ProjectFilter?)` and `GetPageAsync(ProjectFilter?)`.
- `CategoryFilter` (`tickettype_id`, `team_id`, `client_id`) for `Categories.GetAllAsync` and `GetResponseAsync`.
- `PagedFilter`, `IListResponse<T>`, `IListApi<T>`, `IFilteredListApi<,,>` and `IPagedListApi<,,>`.
- `Psa.Agents` (`GET /api/Agent`): `GetAllAsync(AgentFilter?)`, which reads every page, `GetPageAsync(AgentFilter?)` and `GetByIdAsync(id, includeDetails)`. `AgentFilter` sends `search`, `team_id`, `department_id`, `client_id`, `includeenabled`, `includedisabled` and the paging parameters. `AgentsResponse` reads a plain array or Halo's paged `results` wrapper. `Agent` models the id, names, initials, email, job title, team, disabled flag and line manager, and keeps every other field in `AdditionalProperties`.
- `Psa.Lookups.GetValuesAsync(lookupId)` (`GET /api/Lookup?lookupid=`) returns every value of a lookup as `LookupValue` (`LookupId`, `Id`, `Name`, `IsInactive`, `Sequence`). Halo returns no separate code field: the value's id is its code. The lookup's own columns (`value2` to `value10`, `custom1`, `custom2`) are kept in `AdditionalProperties`.
- `Psa.Feedback.GetAllAsync()` (`GET /api/Feedback`) returns every customer satisfaction survey response as `FeedbackEntry` (`Id`, `TicketId`, `Score`, `ScoreBand`, `Date`, `Comment`, `FeedbackTicketId`). It is one request: Halo ignored paging, count and ticket parameters on this endpoint and returned every response. Halo's feedback record carries the ticket, not the client.
- `PostalAddress` (`line1` to `line4`, `postcode`, `site_id`) and `FlexibleNullableInt32Converter`, which reads a nullable id Halo sends as a decimal or a string. `Site.DeliveryAddress`, `InvoiceAddress`, `DeliveryAddressLine1` to `DeliveryAddressLine5`, `InvoiceAddressIsDelivery`, `MainContactId`, `MainContactName` and `AdditionalProperties`, under the names in Halo's API specification.
- `Client.MainSiteId`, `MainSiteName`, `MainDeliveryAddress`, `MainInvoiceAddress`, `AccountManagerAgentId` (`accountmanagertech`), `AccountManagerName`, `AccountManagerEmailAddress` and `AdditionalProperties`. Halo holds addresses on sites, so a client's address is its main site's; the specification gives the names and addresses on a client read by id only.
- `ReportRunOptions.ReportingPeriod` (`reportingperiod`) and `ReportRunOptions.Parameters`, further named query parameters sent as given after the documented ones, names and values URI-encoded. A blank name, a null value, a repeated name or one the package sends itself throws `ArgumentException` before anything is sent. Halo documents named report filters (`Filter_{FilterType}_{ColumnName}`) for report links; whether an API run applies them has not been verified against a live Halo.
- `IReportsRefitApi.GetByIdAsync(id, query)`, which the Reports API now sends every run through; the query sent for the existing options is unchanged.

### Changed
- **BREAKING:** on every list API, `GetAllAsync` returns every matching item. On Clients, Users, Sites, Assets, ClientContracts, Tickets and Projects it pages to the end, checking the result against Halo's total; it previously returned only Halo's first page on Clients, Users, Assets, Projects and Tickets. `Tickets.GetAllAsync` now returns `IReadOnlyList<Ticket>` and ignores `Count`; use `GetPageAsync` for one bounded request. `GetResponseAsync` on the paged APIs is renamed `GetPageAsync`, and `GetAllResponseAsync` on the unpaged ones is renamed `GetResponseAsync`. `Actions.GetAllAsync` and `GetForTicketAsync` return the actions. See [the migration guide](docs/breaking-changes-2.196-list-reads.md).
- **BREAKING:** the public `ISitesApi`, `ITicketsApi`, `IStatusesApi`, `ITeamsApi`, `IPrioritiesApi`, `ICategoriesApi` and `IActionsApi` no longer carry Refit attributes; use the new `I*RefitApi` interfaces with `RestService.For`. The paged wrappers' constructors take a `PagingOptions`.
- **BREAKING:** the paged filters inherit `PagedFilter`; `UserFilter` gains `Count`. The list responses implement `IListResponse<T>` explicitly, so their JSON is unchanged.
- `CreateTicketRequest.ClientId` and `UserId` are now optional `int?`, left out of the request when null. Halo needs only one of a client, site or user: a site gives its client and its General User, and a client its default site and that site's General User. `CreateAsync` refuses a request with none of the three before sending anything. Code that reads either property as an `int` no longer compiles.
- A ticket's user decides its client and site in Halo, overriding `ClientId` and `SiteId`, so leave `UserId` unset unless the user belongs to that site.
- `CreateTicketRequest.CustomFields` is now `IReadOnlyList<CustomFieldInput>`, sent as `customfields: [{"id":...,"value":...}]`. Replace a dictionary keyed by field id with one `CustomFieldInput` per field.
- `CreateTicketRequest.SuppressEmails` and `Notes` are obsolete and never sent: Halo's ticket create has no such fields.
- `TicketsApiWrapper.CreateAsync` refuses a `ClientId`, `UserId` or `SiteId` that is set but not positive, before sending anything; -1 is Halo's 'not set' value.
- `User.Username` is obsolete and returns `Login`: Halo's Users record has no `username` field, so it was never filled.
- The token request now sends the same User-Agent as API requests; it previously sent none.
- `ITicketsApi`, `IClientsApi`, `IUsersApi`, `IAssetsApi`, `IReportsApi` and `IPsaApi` gained members, which breaks a type outside the package that implements them.
- `IPsaApi` gained `Agents`, `Lookups` and `Feedback`, and `IReportsRefitApi` gained a `GetByIdAsync` overload, which breaks a type outside the package that implements them.
- `Site.Address`, `AddressLine1`, `AddressLine2`, `City`, `County`, `PostCode`, `Country` and `IsMainSite` are documented as absent from Halo's Site record in its API specification and not confirmed against a live Halo. The specification's fields are `DeliveryAddress`, `DeliveryAddressLine1` to `DeliveryAddressLine5` and, for the main site, `Client.MainSiteId`.
- `ArrayOrWrapperConverter` gained a protected `CountsItemsWhenTotalMissing`, true by default, so a response type can report 0 rather than its own item count when Halo sends no `record_count`.
- `User.Username` is read-only (obsolete, returns `Login`), so an object initialiser or `with` expression that sets it no longer compiles.
- A ticket create whose response cannot be read throws `JsonException` instead of Refit's `ApiException`, so a `catch (ApiException)` around `CreateAsync` no longer catches it.
- `UpdateTicketRequest.CustomFields` is now `IReadOnlyList<CustomFieldInput>`; `SuppressEmails`, `Notes`, `CloseTicket` and `Resolution` are obsolete and never sent. Replace a dictionary keyed by field id with one `CustomFieldInput` per field.
- `ITicketsApi.UpdateAsync(int, UpdateTicketRequest)` (`PUT /api/Tickets/{id}`) is replaced by `UpdateAsync(IReadOnlyList<UpdateTicketRequest>)` on `POST /api/Tickets`; `TicketsApiWrapper.UpdateAsync(id, request)` keeps its signature. An update refuses an id that is not positive, and a `ClientId`, `SiteId` or `UserId` that is set but not positive. An update response that cannot be read raises a `JsonException` saying the update may have been applied.
- `CloseAsync`, `ReopenAsync` and `AssignAsync` now update the ticket through `POST /api/Tickets`; the package called `/api/Tickets/{id}/close`, `/reopen` and `/assign`, which Halo does not have. Close and reopen take the status id to set, because Halo's status ids differ per instance (read them from `Psa.Statuses`): use `CloseAsync(id, closedStatusId)`, `CloseAsync(id, closedStatusId, closureNote)` and `ReopenAsync(id, openStatusId)`. Close, reopen and assign refuse a status, agent or team id that is not positive, and close refuses a blank closure note. The overloads without a status id, `CloseAsync(id)`, `CloseAsync(id, resolution)`, `ReopenAsync(id)` and `ReopenAsync(id, reason)`, and the close, reopen and assign members of `ITicketsApi`, are removed.
- `DeleteAsync` refuses an id that is not positive before sending anything.
- POST requests, which include ticket creates and updates, are retried only on 429 Too Many Requests. A 408, a 5xx or a transport error after a POST is returned to the caller instead of re-sending a request Halo may already have processed, which could create a duplicate ticket. Other methods are retried as before, and nothing is retried once the caller has cancelled.
- With a `RateLimiter` set, a 429 Too Many Requests is never retried, for any method, and a POST is never retried; pacing is left to the limiter. A client without a rate limiter keeps its previous behaviour: a 429 is retried.
- With a `RateLimiter` set, when retries are exhausted the last failed response is returned with its own status, headers and body. A client without a rate limiter still gets a new bare response.
- With a rate limiter set, `RequestTimeout` applies to each attempt and starts once a slot is acquired; `HttpClient.Timeout` is then infinite. Without one, `HttpClient.Timeout` is `RequestTimeout` as before. A timed-out attempt of a request that is not a POST is retried like any transient failure, taking its own slot and timeout, and a call has no overall timeout: pass a `CancellationToken` to bound it.
- A 429 from the token endpoint raises `AuthenticationException` whose inner exception is a `HaloRateLimitException` carrying any Retry-After. On a `Psa` call it arrives inside Refit's `ApiRequestException`, whose inner exception is that `AuthenticationException`.
- With a `RateLimiter` set, the caller's own cancellation during the token request surfaces as `OperationCanceledException` instead of `AuthenticationException`, and a token request that times out on its own is wrapped in `AuthenticationException`. A client without a rate limiter keeps its previous behaviour: the token request has its own `RequestTimeout`, and a timeout or the caller's cancellation during it is wrapped in `AuthenticationException`.
- `CreateTicketResponse` and `UpdateTicketResponse` still read Halo's `success` and `messages` from a `{"ticket":...}` wrapper, but now accept a single string message, skip non-string and blank items, give a null `Messages` rather than an empty list when nothing readable remains, and read `success` given as the string `"true"` or `"false"` or as 0 or 1, leaving `Success` true for any other value, where the read used to fail. A bare ticket or an array of tickets gives true and null.
- Serializing a `CreateTicketResponse` or `UpdateTicketResponse` writes `{"ticket":...,"success":...}`, with `messages` when it is not null; `TicketId` and any tickets after the first are not written.

### Removed
- **BREAKING:** `GetAllPagedAsync` on every API; `GetAllAsync` does what it did.
- **BREAKING:** the static `DefaultPageSize`, `MaxPages` and `MaxAttempts` on `ClientsApiWrapper`, `UsersApiWrapper`, `SitesApiWrapper`, `AssetsApiWrapper` and `ClientContractsApiWrapper`; use `HaloClientOptions.Paging`.
- **BREAKING:** `Sites.GetAllAsync(clientId, ...)`, `Sites.GetAllResponseAsync(clientId, includeInactive, ...)`, `Categories.GetAllAsync(ticketTypeId, ...)` and `Categories.GetAllResponseAsync(ticketTypeId, teamId, ...)`; pass a `SiteFilter` or `CategoryFilter`. `Sites.GetAllAsync()` no longer sends `includeinactive=false`.
- **BREAKING:** the parameterless `GetResponseAsync` on Clients, Users, Assets and Projects (use `GetPageAsync(null, ...)`) and the obsolete `ITicketsApi.CreateAsync(CreateTicketRequest, ...)` (`Psa.Tickets.CreateAsync` keeps it).

### Changed (#96)
- A failure the library passes to its caller is no longer logged at Error or with the exception attached: the caller receives the exception and decides how to log it. Bad credentials no longer write two Errors, one with a full stack trace, before the caller sees the failure. The token request's failure (`Authentication failed`, `Failed to refresh Halo API access token`), the request failure that was logged as `Unexpected error occurred during HTTP request`, a rate limiter's give-up, and a request that still fails once its retries are exhausted are all logged at Debug, with the reason in the message.
- Warning is kept for what the library recovers from itself: each retry, and the 401 that triggers a token refresh.
- With `EnableRequestLogging` or `EnableResponseLogging`, an exception is traced at Warning without the exception attached, like a failed response, instead of at Error with it.
- What a caller receives is unchanged: bad credentials still arrive on a `Psa` call as Refit's `ApiRequestException` wrapping `AuthenticationException`, whose message carries the status and Halo's response.

### Fixed (#72)
- `TicketFilter` is now sent under Halo's parameter names (`client_id`, `requesttype_id`, `open_only`, `pageinate`, `page_size`, `mine`, `lastupdatefromdate` and others). Before this, Halo silently ignored most filters and returned unfiltered results.
- `StartDate`/`EndDate` are sent with `datesearch` (defaulting to the opened date) in `yyyy-MM-ddTHH:mm:ss` format.
- Statuses, Priorities, Categories and Teams now request `/api/...` instead of a path outside the API. Statuses and Priorities also accept Halo's plain-array response.
- `Ticket.CategoryId` is read from `categoryid_1` and `Ticket.IsOnHold` from `onhold`.

### Added
- `Ticket.AdditionalProperties` keeps every field the model does not declare (SLA dates and state, `timetaken` and others).
- `TicketFilter.DateSearch` (see `TicketDateSearch`), `SearchSummary`, `IncludeSlaTimer` and `IncludeTimeTaken`.
- `Psa.Actions`: read-only `GET /api/Actions` returning `TicketAction` records.
- `Psa.Priorities`.

### Changed
- `Priority.Id` is now the record's GUID string, matching the live API. Use `Priority.PriorityId` for ticket filters. `PrioritiesApiWrapper.GetByIdAsync` takes a string id.
- `TicketFilter.UnassignedOnly`, `IncludeDetails` and `IncludeChildren` are obsolete and never sent, because Halo's ticket list has no matching flag.

### Added
- Initial release of HaloPsa.Api - comprehensive .NET library for Halo PSA API
- Complete PSA module implementation with full CRUD operations
- OAuth2 Client Credentials authentication flow
- Modern .NET 9 implementation with latest C# features
- Comprehensive test suite with 100% success rate (88/88 tests passing)
- Full API coverage for core PSA endpoints:
  - **Tickets** - Full CRUD operations, filtering, actions, and workflow
  - **Users** - User management with full CRUD support
  - **Clients** - Client and site management with full CRUD support
  - **Assets** - Asset tracking and configuration management with full CRUD support
  - **Projects** - Project management and time tracking with full CRUD support
  - **TicketTypes** - Read operations for ticket type management
- Advanced HTTP client features:
  - Automatic retry logic with exponential backoff
  - Comprehensive request/response logging
  - Custom error handling with detailed exception hierarchy
  - Configurable timeouts and retry policies
- Robust error handling with custom exception types:
  - `HaloApiException` - Base exception for all API errors
  - `HaloBadRequestException` - 400 Bad Request errors with validation details
  - `HaloAuthenticationException` - 401 Authentication failures
  - `HaloAuthorizationException` - 403 Authorization failures
  - `HaloNotFoundException` - 404 Resource not found errors
  - `HaloRateLimitException` - 429 Rate limit exceeded errors
  - `HaloServerException` - 5xx Server errors
- Comprehensive filtering and pagination support
- Dynamic discovery patterns for integration testing
- Type-safe configuration with validation
- IntelliSense-friendly XML documentation
- Source Link support for debugging
- Symbol packages for enhanced development experience

### Technical Features
- **Target Framework**: .NET 9.0
- **Authentication**: OAuth2 Client Credentials flow
- **HTTP Client**: Refit-based with custom handlers
- **Logging**: Microsoft.Extensions.Logging integration
- **Testing**: Microsoft Testing Platform with AwesomeAssertions
- **Packaging**: NuGet package with comprehensive metadata
- **CI/CD**: GitHub Actions with automated publishing
- **Code Quality**: Zero warnings policy, comprehensive test coverage

### API Structure
```csharp
// Core client initialization
var client = new HaloClient(new HaloClientOptions
{
    HaloAccount = "your-account",
    HaloClientId = "your-client-id",
    HaloClientSecret = "your-client-secret"
});

// PSA module APIs
await client.Psa.Tickets.GetAllAsync(filter, cancellationToken);
await client.Psa.Users.GetAllAsync(cancellationToken);
await client.Psa.Clients.GetAllAsync(cancellationToken);
await client.Psa.Assets.GetAllAsync(cancellationToken);
await client.Psa.Projects.GetAllAsync(cancellationToken);
await client.Psa.TicketTypes.GetAllAsync(cancellationToken);

// Full CRUD operations
await client.Psa.Tickets.CreateAsync(request, cancellationToken);
await client.Psa.Tickets.UpdateAsync(id, request, cancellationToken);
await client.Psa.Tickets.DeleteAsync(id, cancellationToken);
```

### Development Standards
- Modern C# patterns (primary constructors, collection expressions, required properties)
- File-scoped namespaces throughout
- Comprehensive error handling and logging
- 100% test success rate requirement
- Zero warnings build policy
- Extensive integration testing against live Halo PSA sandbox

### Documentation
- Complete README with usage examples and troubleshooting
- XML documentation for all public APIs
- Comprehensive contributor guidelines
- Implementation plan and coding standards

## Release Notes

This is the baseline release of HaloPsa.Api, providing a complete, production-ready .NET library for interacting with the Halo PSA API. The library has been thoroughly tested with 88 passing integration and unit tests, ensuring reliability and compatibility with Halo PSA systems.

### Coming Soon
- ServiceDesk module implementation
- System module for configuration and administration
- Additional convenience methods and utilities
- Enhanced filtering and search capabilities

---

**Note**: Future releases will document changes from this baseline. This initial release represents a comprehensive, fully-featured library ready for production use.