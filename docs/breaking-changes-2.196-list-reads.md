# Breaking change in 2.196: unified list reads

This release changes how every list endpoint is read. It ships as a 2.196.x patch, because the package's major and
minor versions follow the Halo API version, but it is a breaking change: code that used the removed or renamed
members no longer compiles, and some calls that still compile now return more rows.

## What changed, in one sentence

On every list API, `GetAllAsync` now returns every matching item, and nothing named `GetAll` returns a partial list.

## Why

- **The first-page trap.** `GetAllAsync` on Clients, Users, Assets, Projects and Tickets sent one request and returned
  whatever Halo sent back. Without `pageinate=true` Halo caps that list (at 50 for sites, for example), so a method
  called "get all" silently returned some. Only the separate `GetAllPagedAsync` read to the end, and only on some APIs.
- **Duplication.** Each paged wrapper carried its own `DefaultPageSize`, `MaxPages` and `MaxAttempts` statics, its
  own copy of the paging loop, its own filter clone and the same long documentation. Projects had no paged read at
  all. Every new endpoint meant copying all of it again.

There is now one generic implementation, and each API supplies only its Refit call.

## Paged list APIs

Clients, Users, Sites, Assets, ClientContracts, Tickets and Projects implement
`IPagedListApi<TItem, TFilter, TResponse>`:

| Member | Behaviour |
|---|---|
| `GetAllAsync(CancellationToken)` | Every item, paging to the end |
| `GetAllAsync(TFilter?, CancellationToken)` | Every matching item, paging to the end |
| `GetPageAsync(TFilter?, CancellationToken)` | One request, with the filter sent exactly as given; the raw response |

`GetAllAsync` reads page by page until Halo returns an empty page, checks the result against the `record_count`
Halo reports, starts again if that total moves part-way through, and throws `InvalidOperationException` rather than
return a list it knows is incomplete. It always sends `pageinate=true`, never sends `count`, and uses the filter's
`PageSize` when it is positive or `PagingOptions.DefaultPageSize` otherwise. Every other filter property is sent as
given.

`GetPageAsync` is the one to use for a single bounded request, such as the first 50 tickets.

## Before and after

| Before | After |
|---|---|
| `Clients.GetAllAsync(ct)` (first page only) | `Clients.GetAllAsync(ct)` (every client) |
| `Clients.GetAllPagedAsync(filter, ct)` | `Clients.GetAllAsync(filter, ct)` |
| `Clients.GetResponseAsync(ct)` | `Clients.GetPageAsync(null, ct)` |
| `Clients.GetResponseAsync(filter, ct)` | `Clients.GetPageAsync(filter, ct)` |
| `Users.GetAllAsync(filter, ct)` (one page) | `Users.GetAllAsync(filter, ct)` (every page), or `Users.GetPageAsync(filter, ct)` for one |
| `Users.GetAllPagedAsync(filter, ct)` | `Users.GetAllAsync(filter, ct)` |
| `Users.GetResponseAsync(...)` | `Users.GetPageAsync(...)` |
| `Assets.GetAllAsync(ct)` (first page only) | `Assets.GetAllAsync(ct)` (every asset) |
| `Assets.GetAllPagedAsync(filter, ct)` | `Assets.GetAllAsync(filter, ct)` |
| `Assets.GetResponseAsync(...)` | `Assets.GetPageAsync(...)` |
| `ClientContracts.GetAllPagedAsync(filter, ct)` | `ClientContracts.GetAllAsync(filter, ct)` |
| `ClientContracts.GetResponseAsync(filter, ct)` | `ClientContracts.GetPageAsync(filter, ct)` |
| `Sites.GetAllAsync(ct)` | `Sites.GetAllAsync(ct)`; no longer sends `includeinactive=false`, so Halo's own default applies |
| `Sites.GetAllAsync(clientId, ct)` | `Sites.GetAllAsync(new SiteFilter { ClientId = clientId }, ct)` |
| `Sites.GetAllPagedAsync(filter, ct)` | `Sites.GetAllAsync(filter, ct)` |
| `Sites.GetAllResponseAsync(filter, ct)` | `Sites.GetPageAsync(filter, ct)` |
| `Sites.GetAllResponseAsync(clientId, includeInactive, ct)` | `Sites.GetPageAsync(new SiteFilter { ClientId = clientId, IncludeInactive = includeInactive }, ct)` |
| `Tickets.GetAllAsync(ct)` returning `TicketsResponse` | `Tickets.GetPageAsync(null, ct)` for one request, or `Tickets.GetAllAsync(ct)` for every ticket |
| `Tickets.GetAllAsync(filter, ct)` returning `TicketsResponse` | `Tickets.GetPageAsync(filter, ct)` for one request, or `Tickets.GetAllAsync(filter, ct)` for every ticket |
| `Projects.GetAllAsync(ct)` (first page only) | `Projects.GetAllAsync(ct)` (every project) |
| `Projects.GetResponseAsync(ct)` | `Projects.GetPageAsync(null, ct)`, or with the new `ProjectFilter` |
| `XApiWrapper.DefaultPageSize`, `MaxPages`, `MaxAttempts` | `HaloClientOptions.Paging` (`PagingOptions`) |

**Take care with Tickets.** `Tickets.GetAllAsync(filter, ct)` used to send one request and honour `Count`. It now
reads every matching ticket, ignoring `Count`, `Paginate` and `PageNo`. On a large tenant with a loose filter that is
many requests. Move code that wants a bounded list to `GetPageAsync`.

## Lists that do not page

Halo's `CustomTable`, `Category`, `Status`, `Priority`, `Team`, `TicketType` and `Actions` endpoints take no
`page_no`, so one request is the whole list. Their `GetAllAsync` returns the items, and the raw response is
`GetResponseAsync`:

| Before | After |
|---|---|
| `Statuses.GetAllResponseAsync(ct)` | `Statuses.GetResponseAsync(ct)` |
| `Priorities.GetAllResponseAsync(ct)` | `Priorities.GetResponseAsync(ct)` |
| `Teams.GetAllResponseAsync(ct)` | `Teams.GetResponseAsync(ct)` |
| `Categories.GetAllResponseAsync(ticketTypeId, teamId, ct)` | `Categories.GetResponseAsync(new CategoryFilter { TicketTypeId = ticketTypeId, TeamId = teamId }, ct)` |
| `Categories.GetAllAsync(ticketTypeId, ct)` | `Categories.GetAllAsync(new CategoryFilter { TicketTypeId = ticketTypeId }, ct)` |
| `Actions.GetAllAsync(filter, ct)` returning `ActionsResponse` | `Actions.GetAllAsync(filter, ct)` returning the actions, or `Actions.GetResponseAsync(filter, ct)` |
| `Actions.GetForTicketAsync(ticketId, ct)` returning `ActionsResponse` | Returns the actions |

`CustomTables` keeps `GetAllAsync(filter, ct)` and `GetResponseAsync(filter, ct)`; `TicketTypes` is unchanged.

## Interfaces and constructors

- The public interfaces no longer carry Refit attributes. `ISitesApi`, `ITicketsApi`, `IStatusesApi`, `ITeamsApi`,
  `IPrioritiesApi`, `ICategoriesApi` and `IActionsApi` were both; the HTTP definitions are now `ISitesRefitApi`,
  `ITicketsRefitApi` and so on, alongside the existing `IClientsRefitApi` and others. Code that called
  `RestService.For<ITicketsApi>` should use `RestService.For<ITicketsRefitApi>`.
- `IClientsApi`, `IUsersApi`, `ISitesApi`, `IAssetsApi`, `IClientContractsApi`, `ITicketsApi` and `IProjectsApi`
  extend `IPagedListApi<,,>`; `ICustomTablesApi` and `ICategoriesApi` extend `IFilteredListApi<,,>`; every list API
  extends `IListApi<T>`. `ITicketsApi` no longer has the obsolete `CreateAsync(CreateTicketRequest, ...)`; the
  wrapper still offers it.
- The paged wrappers take the paging limits: `new ClientsApiWrapper(refitApi, PagingOptions.Default)`, and
  `new TicketsApiWrapper(refitApi, PagingOptions.Default, readOnly)`. The unpaged wrappers take the matching
  `I*RefitApi`.
- `ClientFilter`, `UserFilter`, `SiteFilter`, `AssetFilter`, `ClientContractFilter`, `TicketFilter` and the new
  `ProjectFilter` inherit `PagedFilter`, which holds `Count`, `Paginate`, `PageNo` and `PageSize`. `UserFilter` gains
  `Count` as a result. They are sent under the same names as before.
- The list responses implement `IListResponse<T>` explicitly. Their JSON shape and named properties (`Clients`,
  `Tickets` and so on) are unchanged.

## Paging limits

The limits that were static on each wrapper are now one setting:

```csharp
var client = new HaloClient(new HaloClientOptions
{
    Account = "your-account",
    ClientId = "your-client-id",
    ClientSecret = "your-client-secret",
    Paging = new PagingOptions { DefaultPageSize = 50, MaxPages = 2000, MaxAttempts = 3 }
});
```

The defaults (100, 1000 and 3) are the values the wrappers used before, so leaving `Paging` unset changes nothing.

## Examples

Before:

```csharp
var firstPage = await client.Psa.Clients.GetAllAsync(cancellationToken);
var everyClient = await client.Psa.Clients.GetAllPagedAsync(new ClientFilter { IncludeInactive = false }, cancellationToken);
var tickets = await client.Psa.Tickets.GetAllAsync(new TicketFilter { Count = 50 }, cancellationToken);
foreach (var ticket in tickets.Tickets) { }
```

After:

```csharp
var everyClient = await client.Psa.Clients.GetAllAsync(new ClientFilter { IncludeInactive = false }, cancellationToken);
var page = await client.Psa.Tickets.GetPageAsync(new TicketFilter { Count = 50 }, cancellationToken);
foreach (var ticket in page.Tickets) { }
var everyOpenTicket = await client.Psa.Tickets.GetAllAsync(new TicketFilter { OpenOnly = true }, cancellationToken);
var projects = await client.Psa.Projects.GetAllAsync(new ProjectFilter { ClientId = 21 }, cancellationToken);
```
