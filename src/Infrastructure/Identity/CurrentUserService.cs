using System.Security.Claims;
using Application.Common.Abstractions.Identity;
using Microsoft.AspNetCore.Http;

namespace Infrastructure.Identity;

/// <summary>
/// Scoped implementation of <see cref="ICurrentUser"/> and
/// <see cref="ICurrentUserSetter"/> for HTTP request contexts.
///
/// On the first read of any property the claims are lazily resolved from
/// <see cref="IHttpContextAccessor"/> and cached in the scoped
/// <see cref="CurrentUserContext"/> for the lifetime of the request.
///
/// Fallback chain:
/// <list type="number">
///   <item>UserName claim (name / given_name) if present.</item>
///   <item>Email claim if no name claim.</item>
///   <item>UserId (sub / nameidentifier) as last resort — never empty.</item>
/// </list>
/// </summary>
internal sealed class CurrentUserService(
    IHttpContextAccessor httpContextAccessor,
    CurrentUserContext   context)
    : ICurrentUser, ICurrentUserSetter
{
    private bool _resolved;

    #region ICurrentUser — lazy resolution on first access

    public string UserId => Resolved().UserId;
    public string UserName => Resolved().UserName;
    public string? Email => Resolved().Email;
    public IReadOnlyList<string> Roles => Resolved().Roles;
    public bool IsAuthenticated => Resolved().IsAuthenticated;
    public bool IsProcessAccount => Resolved().IsProcessAccount;

    public IReadOnlyDictionary<string, string> AdditionalClaims =>
        Resolved().AdditionalClaims;

    public bool IsInRole(string role) =>
        Resolved().Roles.Contains(role, StringComparer.OrdinalIgnoreCase);

    #endregion ICurrentUser — lazy resolution on first access

    #region ICurrentUserSetter

    public void SetProcessName(string processName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(processName);

        context.UserId = processName;
        context.UserName = processName;
        context.Email = null;
        context.Roles = [];
        context.IsAuthenticated = false;
        context.IsProcessAccount = true;
        _resolved = true;
    }

    public void SetFromRegistration(string userId, string email, string userName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        context.UserId = userId;
        context.UserName = userName;
        context.Email = email;
        context.Roles = [];
        context.IsAuthenticated = false;
        context.IsProcessAccount = false;
        _resolved = true;
    }

    public void SetManually(
        string userId,
        string userName,
        string? email = null,
        IEnumerable<string>? roles = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);

        context.UserId = userId;
        context.UserName = userName;
        context.Email = email;
        context.Roles = roles?.ToList() ?? [];
        context.IsAuthenticated = true;
        context.IsProcessAccount = false;
        _resolved = true;
    }

    #endregion ICurrentUserSetter

    #region Lazy resolution from HttpContext claims

    private CurrentUserContext Resolved()
    {
        // If SetProcessName / SetFromRegistration / SetManually was already
        // called this scope, skip claim resolution entirely.
        if (_resolved) return context;

        _resolved = true;

        var principal = httpContextAccessor.HttpContext?.User;

        if (principal?.Identity?.IsAuthenticated != true)
        {
            // No authenticated principal — context remains blank.
            // AuditInterceptor will catch this if a DB write is attempted.
            return context;
        }

        var userId = GetClaim(principal,
            ClaimTypes.NameIdentifier,
            "sub",
            "uid");

        var email = GetClaim(principal,
            ClaimTypes.Email,
            "email");

        // Fallback chain: name claim → email → userId (never blank).
        var userName =
            GetClaim(principal, ClaimTypes.Name, "name", "given_name", "preferred_username")
            ?? email
            ?? userId;

        context.UserId = userId ?? string.Empty;
        context.UserName = userName ?? string.Empty;
        context.Email = email;
        context.IsAuthenticated = true;
        context.IsProcessAccount = false;

        context.Roles = [.. principal.Claims
            .Where(c => c.Type is ClaimTypes.Role or "role" or "roles")
            .Select(c => c.Value)];

        // Collect everything else for extensibility.
        var knownTypes = new HashSet<string>
        {
            ClaimTypes.NameIdentifier, "sub", "uid",
            ClaimTypes.Email, "email",
            ClaimTypes.Name, "name", "given_name", "preferred_username",
            ClaimTypes.Role, "role", "roles"
        };

        context.AdditionalClaims = principal.Claims
            .Where(c => !knownTypes.Contains(c.Type))
            .GroupBy(c => c.Type)
            .ToDictionary(g => g.Key, g => g.Last().Value);

        return context;
    }

    // Returns the first non-whitespace value across a set of claim type aliases.
    private static string? GetClaim(ClaimsPrincipal principal, params string[] claimTypes)
    {
        foreach (var type in claimTypes)
        {
            var value = principal.FindFirstValue(type);
            if (!string.IsNullOrWhiteSpace(value)) return value;
        }
        return null;
    }

    #endregion Lazy resolution from HttpContext claims
}