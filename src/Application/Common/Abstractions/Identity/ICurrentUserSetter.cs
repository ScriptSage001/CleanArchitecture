namespace Application.Common.Abstractions.Identity;

/// <summary>
/// Write side of the current-user abstraction.
/// Implemented by the same concrete class as <see cref="ICurrentUser"/>,
/// but exposed as a separate interface so that:
/// <list type="bullet">
///   <item>Application handlers can only read (they depend on <see cref="ICurrentUser"/>).</item>
///   <item>Background jobs, event consumers, and the registration flow can
///         set the identity without exposing mutation to the rest of the app.</item>
/// </list>
///
/// <para>
/// Typical call sites:
/// <code>
/// // Background job host startup
/// _currentUserSetter.SetProcessName("job:nightly-invoice-generator");
///
/// // Event consumer
/// _currentUserSetter.SetProcessName("consumer:order-events");
///
/// // New user registration — no principal in HttpContext yet
/// _currentUserSetter.SetFromRegistration(command.UserId, command.Email);
/// </code>
/// </para>
/// </summary>
public interface ICurrentUserSetter
{
    /// <summary>
    /// Sets the current scope to a named process / system account.
    /// Use this in background jobs and event consumers.
    ///
    /// <paramref name="processName"/> should follow the convention
    /// <c>job:&lt;name&gt;</c> or <c>consumer:&lt;name&gt;</c> so audit
    /// records are clearly distinguishable from human-user actions.
    /// </summary>
    void SetProcessName(string processName);

    /// <summary>
    /// Seeds the current scope from a new-user registration command,
    /// where no JWT principal exists yet but we still need a valid
    /// auditor identity for the initial DB write.
    /// </summary>
    void SetFromRegistration(string userId, string email, string userName);

    /// <summary>
    /// Explicitly overrides the current user from a set of raw claim values.
    /// Useful in integration tests or custom middleware that fabricates a principal.
    /// </summary>
    void SetManually(
        string userId,
        string userName,
        string? email = null,
        IEnumerable<string>? roles = null);
}