namespace Infrastructure.Identity;

/// <summary>
/// Internal scoped state bag that backs both the read interface
/// (<see cref="ICurrentUser"/>) and the write interface
/// (<see cref="ICurrentUserSetter"/>).
///
/// Never expose this class outside the Infrastructure assembly.
/// All external code depends only on the Application-layer interfaces.
/// </summary>
internal sealed class CurrentUserContext
{
    // Backing fields with safe defaults.
    // These are only used when neither HTTP claims nor an explicit setter
    // have populated the context — should never reach the DB in production
    // because the AuditInterceptor guards against it.
    private string _userId = string.Empty;
    private string _userName = string.Empty;

    public string UserId { get => _userId; set => _userId = value; }
    public string UserName { get => _userName; set => _userName = value; }
    public string? Email { get; set; }
    public List<string> Roles { get; set; } = [];
    public Dictionary<string, string> AdditionalClaims { get; set; } = [];
    public bool IsAuthenticated { get; set; }
    public bool IsProcessAccount { get; set; }
}