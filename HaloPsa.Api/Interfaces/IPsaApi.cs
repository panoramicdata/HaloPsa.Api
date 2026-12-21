using HaloPsa.Api.Infrastructure;

namespace HaloPsa.Api.Interfaces;

/// <summary>
/// Interface for PSA (Professional Services Automation) operations in Halo
/// </summary>
public interface IPsaApi
{
	/// <summary>
	/// Gets the Tickets API for ticket management operations
	/// </summary>
	TicketsApiWrapper Tickets { get; }

	/// <summary>
	/// Gets the TicketTypes API for ticket type operations
	/// </summary>
	TicketTypesApiWrapper TicketTypes { get; }

	/// <summary>
	/// Gets the Statuses API, which lists the statuses this installation defines.
	/// </summary>
	/// <remarks>
	/// Exposed so a caller can resolve a status <i>name</i> to the id a ticket update needs. Without
	/// it the only way to set a status is to hardcode an id, and status ids differ per installation -
	/// so a hardcoded value writes the wrong status rather than failing.
	/// </remarks>
	StatusesApiWrapper Statuses { get; }

	/// <summary>
	/// Gets the Priorities API, which lists priorities per SLA so a priority name can be resolved to
	/// the <c>priorityid</c> that ticket filters take.
	/// </summary>
	PrioritiesApiWrapper Priorities { get; }

	/// <summary>
	/// Gets the Teams API
	/// </summary>
	TeamsApiWrapper Teams { get; }

	/// <summary>
	/// Gets the Categories API
	/// </summary>
	CategoriesApiWrapper Categories { get; }

	/// <summary>
	/// Gets the Actions API, which reads a ticket's notes and history. Read-only.
	/// </summary>
	ActionsApiWrapper Actions { get; }

	/// <summary>
	/// Gets the Users API for user management operations
	/// </summary>
	UsersApiWrapper Users { get; }

	/// <summary>
	/// Gets the Clients API for client management operations
	/// </summary>
	ClientsApiWrapper Clients { get; }

	/// <summary>
	/// Gets the Assets API for asset management operations
	/// </summary>
	AssetsApiWrapper Assets { get; }

	/// <summary>
	/// Gets the Projects API for project management operations
	/// </summary>
	ProjectsApiWrapper Projects { get; }

	/// <summary>
	/// Gets the Sites API, which lists the sites beneath each client.
	/// </summary>
	/// <remarks>
	/// A Halo client is a container for one or more sites, and a ticket carries both ids. A caller that
	/// keys its own records on the site rather than the client needs this to enumerate them at all.
	/// </remarks>
	SitesApiWrapper Sites { get; }

	/// <summary>
	/// Gets the Reports API, which runs saved reports and returns their rows. Read-only.
	/// </summary>
	ReportsApiWrapper Reports { get; }

	/// <summary>
	/// Gets the Client Contracts API. Read-only.
	/// </summary>
	ClientContractsApiWrapper ClientContracts { get; }

	/// <summary>
	/// Gets the Custom Tables API. Read-only.
	/// </summary>
	CustomTablesApiWrapper CustomTables { get; }

	/// <summary>
	/// Gets the Agents API. Read-only.
	/// </summary>
	AgentsApiWrapper Agents { get; }

	/// <summary>
	/// Gets the Lookups API, which reads the values of a lookup. Read-only.
	/// </summary>
	LookupsApiWrapper Lookups { get; }

	/// <summary>
	/// Gets the Feedback API, which reads customer satisfaction survey responses. Read-only.
	/// </summary>
	FeedbackApiWrapper Feedback { get; }
}