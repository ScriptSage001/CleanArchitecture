using CoreKernel.DomainMarkers.Auditing;
using CoreKernel.DomainMarkers.SoftDeletion;
using CoreKernel.DomainMarkers.Tracing;
using CoreKernel.Primitives.Entities;
using Domain.Entities;
using Domain.Events;
using Domain.Identifiers;
using Domain.ValueObjects;

namespace Domain.AggregateRoots;

/// <summary>
/// Represents a user in the system.
/// </summary>
/// <remarks>
/// This entity maps to the <c>Users</c> table in the database.
/// </remarks>
public sealed class User : AggregateRoot<UserId>, IAuditable, ITimeStamped, ISoftDeletable
{
    private readonly List<RefreshToken> _refreshTokens = [];

    #region Constructor

    /// <summary>
    /// Parameterless constructor for EF Core.
    /// </summary>
    private User() : base() { }

    /// <summary>
    /// Initializes a new instance of the <see cref="User"/> class.
    /// </summary>
    /// <param name="id"></param>
    /// <param name="userName"></param>
    /// <param name="email"></param>
    /// <param name="fullName"></param>
    /// <param name="passwordHash"></param>
    private User(UserId id, UserName userName, Email email, string fullName, string passwordHash)
        : base(id)
    {
        UserName = userName;
        Email = email;
        FullName = fullName;
        PasswordHash = passwordHash;
    }
    
    #endregion
    
    #region Properties
    
    /// <summary>
    /// Gets or sets the unique userName for the user.
    /// </summary>
    public UserName UserName { get; private set; }
    
    /// <summary>
    /// Gets or sets the email address of the user.
    /// </summary>
    public Email Email { get; private set; }
    
    /// <summary>
    /// Gets or sets the full name of the user.
    /// </summary>
    public string FullName { get; private set; }
    
    /// <summary>
    /// Gets or sets the hashed password of the user.
    /// </summary>
    public string PasswordHash { get; private set; }

    #region IAuditable
    
    public string CreatedBy { get; set; }
    public string LastModifiedBy { get; set; }

    #endregion

    #region ITimeStamped

    public DateTimeOffset CreatedOn { get; set; }
    public DateTimeOffset LastModifiedOn { get; set; }

    #endregion

    #region ISoftDeletable

    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedOn { get; set; }
    public string? DeletedBy { get; set; }

    #endregion

    // Navigation: owned collection of refresh tokens
    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens.AsReadOnly();

    #endregion

    #region Public Methods

    /// <summary>
    /// Factory method to crate a new <see cref="User"/> instance.
    /// </summary>
    /// <param name="userName"></param>
    /// <param name="email"></param>
    /// <param name="fullName"></param>
    /// <param name="passwordHash"></param>
    /// <param name="correlationId"></param>
    /// <returns></returns>
    public static User Create(UserName userName, Email email, string fullName, string passwordHash, Guid correlationId)
    {
        var user = new User(UserId.New(), userName, email, fullName, passwordHash);
        
        var domainEvent = new UserRegisteredDomainEvent
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email.Value,
            CorrelationId = correlationId
        };
        user.RaiseDomainEvent(domainEvent);
        
        return user;
    }

    public RefreshToken AddRefreshToken(string token, int expirationDays)
    {
        var refreshToken = RefreshToken.Create(Id, token, expirationDays);
        _refreshTokens.Add(refreshToken);
        LastModifiedOn = DateTimeOffset.UtcNow; // Marks user as modified
        return refreshToken;
    }

    public void RevokeRefreshToken(string token, string? reason = null)
    {
        var refreshToken = _refreshTokens.FirstOrDefault(rt => rt.Token == token);
        if (refreshToken is not null)
        {
            refreshToken.Revoke(reason);
            LastModifiedOn = DateTimeOffset.UtcNow; // Marks user as modified
        }
    }

    #endregion
}