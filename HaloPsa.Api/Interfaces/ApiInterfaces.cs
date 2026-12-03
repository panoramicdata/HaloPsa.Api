namespace HaloPsa.Api.Interfaces;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using HaloPsa.Api.Models.Assets;
using HaloPsa.Api.Models.Clients;
using HaloPsa.Api.Models.Projects;
using HaloPsa.Api.Models.TicketTypes;
using HaloPsa.Api.Models.Users;
using Refit;

/// <summary>Interface for user operations</summary>
public interface IUsersApi : IPagedListApi<User, UserFilter, UsersResponse>
{
    /// <summary>
    /// Get a user by ID
    /// </summary>
    Task<User> GetByIdAsync(int id, CancellationToken cancellationToken);
}

/// <summary>Interface for client operations</summary>
public interface IClientsApi : IPagedListApi<Client, ClientFilter, ClientsResponse>
{
    /// <summary>
    /// Get a client by ID
    /// </summary>
    Task<Client> GetByIdAsync(int id, CancellationToken cancellationToken);

    /// <summary>
    /// Get a client by ID, optionally with its details
    /// </summary>
    Task<Client> GetByIdAsync(int id, bool includeDetails, CancellationToken cancellationToken);
}

/// <summary>Interface for ticket type operations</summary>
public interface ITicketTypesApi : IListApi<TicketType>
{
    /// <summary>
    /// Get a ticket type by ID
    /// </summary>
    Task<TicketType> GetByIdAsync(int id, CancellationToken cancellationToken);
}

/// <summary>Interface for asset operations</summary>
public interface IAssetsApi : IPagedListApi<Asset, AssetFilter, AssetsResponse>
{
    /// <summary>
    /// Get an asset by ID
    /// </summary>
    Task<Asset> GetByIdAsync(int id, CancellationToken cancellationToken);
}

/// <summary>Interface for project operations</summary>
public interface IProjectsApi : IPagedListApi<Project, ProjectFilter, ProjectsResponse>
{
    /// <summary>
    /// Get a project by ID
    /// </summary>
    Task<Project> GetByIdAsync(int id, CancellationToken cancellationToken);
}

/// <summary>Internal Refit interface for Users API</summary>
public interface IUsersRefitApi
{
    /// <summary>Gets users matching a filter with response wrapper</summary>
    [Get("/api/Users")]
    Task<UsersResponse> GetResponseAsync([Query] UserFilter? filter, CancellationToken cancellationToken);

    /// <summary>Gets a user by ID</summary>
    [Get("/api/Users/{id}")]
    Task<User> GetByIdAsync(int id, CancellationToken cancellationToken);
}

/// <summary>Internal Refit interface for Clients API</summary>
public interface IClientsRefitApi
{
    /// <summary>Gets a client by ID</summary>
    [Get("/api/Client/{id}")]
    Task<Client> GetByIdAsync(int id, CancellationToken cancellationToken);

    /// <summary>Gets clients matching a filter with response wrapper</summary>
    [Get("/api/Client")]
    Task<ClientsResponse> GetResponseAsync([Query] ClientFilter? filter, CancellationToken cancellationToken);

    /// <summary>Gets a client by ID, optionally with its details</summary>
    [Get("/api/Client/{id}")]
    Task<Client> GetByIdAsync(int id, [Query][AliasAs("includedetails")] bool includeDetails, CancellationToken cancellationToken);
}

/// <summary>Internal Refit interface for TicketTypes API</summary>
public interface ITicketTypesRefitApi
{
    /// <summary>Gets all ticket types</summary>
    [Get("/api/TicketType")]
    Task<IReadOnlyList<TicketType>> GetAllAsync(CancellationToken cancellationToken);

    /// <summary>Gets a ticket type by ID</summary>
    [Get("/api/TicketType/{id}")]
    Task<TicketType> GetByIdAsync(int id, CancellationToken cancellationToken);
}

/// <summary>Internal Refit interface for Assets API</summary>
public interface IAssetsRefitApi
{
    /// <summary>Gets an asset by ID</summary>
    [Get("/api/Asset/{id}")]
    Task<Asset> GetByIdAsync(int id, CancellationToken cancellationToken);

    /// <summary>Gets assets matching a filter with response wrapper</summary>
    [Get("/api/Asset")]
    Task<AssetsResponse> GetResponseAsync([Query] AssetFilter? filter, CancellationToken cancellationToken);
}

/// <summary>Internal Refit interface for Projects API</summary>
public interface IProjectsRefitApi
{
    /// <summary>Gets projects matching a filter with response wrapper</summary>
    [Get("/api/Projects")]
    Task<ProjectsResponse> GetResponseAsync([Query] ProjectFilter? filter, CancellationToken cancellationToken);

    /// <summary>Gets a project by ID</summary>
    [Get("/api/Projects/{id}")]
    Task<Project> GetByIdAsync(int id, CancellationToken cancellationToken);
}
/// <summary>Interface for attachment operations</summary>
public interface IAttachmentsApi { }

/// <summary>Interface for knowledge base operations</summary>
public interface IKnowledgeBaseApi { }

/// <summary>Interface for service catalog operations</summary>
public interface IServiceCatalogApi { }

/// <summary>Interface for workflow operations</summary>
public interface IWorkflowsApi { }

/// <summary>Interface for approval operations</summary>
public interface IApprovalsApi { }

/// <summary>Interface for configuration operations</summary>
public interface IConfigurationApi { }

/// <summary>Interface for integration operations</summary>
public interface IIntegrationApi { }

/// <summary>Interface for audit operations</summary>
public interface IAuditApi { }

/// <summary>Interface for custom field operations</summary>
public interface ICustomFieldsApi { }
