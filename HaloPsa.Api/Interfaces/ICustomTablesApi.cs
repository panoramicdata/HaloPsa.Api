using HaloPsa.Api.Models.CustomTables;
using Refit;

namespace HaloPsa.Api.Interfaces;

/// <summary>
/// Interface for custom table operations. Read-only.
/// </summary>
public interface ICustomTablesApi
{
	/// <summary>
	/// Gets every custom table
	/// </summary>
	Task<IReadOnlyList<CustomTable>> GetAllAsync(CancellationToken cancellationToken);

	/// <summary>
	/// Gets the custom tables matching a filter
	/// </summary>
	Task<IReadOnlyList<CustomTable>> GetAllAsync(CustomTableFilter? filter, CancellationToken cancellationToken);

	/// <summary>
	/// Gets the custom tables matching a filter, with the response wrapper
	/// </summary>
	Task<CustomTablesResponse> GetResponseAsync(CustomTableFilter? filter, CancellationToken cancellationToken);

	/// <summary>
	/// Gets a custom table by ID with its details
	/// </summary>
	Task<CustomTable> GetByIdAsync(int id, CancellationToken cancellationToken);

	/// <summary>
	/// Gets a custom table by ID, with its details when <paramref name="includeDetails"/> is true
	/// </summary>
	Task<CustomTable> GetByIdAsync(int id, bool includeDetails, CancellationToken cancellationToken);
}

/// <summary>Internal Refit interface for the Custom Tables API</summary>
public interface ICustomTablesRefitApi
{
	/// <summary>Gets custom tables matching a filter</summary>
	[Get("/api/CustomTable")]
	Task<CustomTablesResponse> GetResponseAsync([Query] CustomTableFilter? filter, CancellationToken cancellationToken);

	/// <summary>Gets a custom table by ID</summary>
	[Get("/api/CustomTable/{id}")]
	Task<CustomTable> GetByIdAsync(int id, [Query][AliasAs("includedetails")] bool includeDetails, CancellationToken cancellationToken);
}
