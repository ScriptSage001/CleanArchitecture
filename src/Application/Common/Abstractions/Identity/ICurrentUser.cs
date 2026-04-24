namespace Application.Common.Abstractions.Identity;

/// <summary>
/// Read-only view of the user currently in scope for this logical operation.
/// Resolved from JWT claims on HTTP requests, or set explicitly by background
/// jobs and event consumers via <see cref="ICurrentUserSetter"/>.
///
/// Consume this interface anywhere in the Application layer (handlers,
/// domain services, validators). Never inject it into Domain entities.
/// </summary>
public interface ICurrentUser
{
    /// <summary>
    /// The subject claim (sub / nameidentifier) from the token, or a
    /// well-known constant for process accounts (e.g. "job:order-processor").
    /// Never null or empty — implementations must guarantee this.
    /// </summary>
    string UserId { get; }

    /// <summary>
    /// Display name for audit trails.
    /// Falls back to <see cref="UserId"/> when the token carries no name claim.
    /// Never null or empty.
    /// </summary>
    string UserName { get; }

    /// <summary>
    /// Primary email address, or null for process accounts that have none.
    /// </summary>
    string? Email { get; }

    /// <summary>
    /// All roles granted to this principal.
    /// Empty collection for unauthenticated or process accounts with no roles.
    /// </summary>
    IReadOnlyList<string> Roles { get; }

    /// <summary>
    /// Additional claims not covered by the strongly-typed properties above.
    /// Keyed by claim type.
    /// </summary>
    IReadOnlyDictionary<string, string> AdditionalClaims { get; }
        
    /// <summary>
    /// True when this context represents a real authenticated user
    /// (as opposed to a background job or event consumer).
    /// </summary>
    bool IsAuthenticated { get; }

    /// <summary>
    /// True when this context represents a process/system account
    /// rather than a human user.
    /// </summary>
    bool IsProcessAccount { get; }

    /// <summary>
    /// Returns true if the principal holds the given role.
    /// </summary>
    bool IsInRole(string role);
}