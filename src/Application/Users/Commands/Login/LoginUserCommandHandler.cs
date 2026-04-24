using Application.Common.Abstractions.Authentication;
using Application.Common.Abstractions.Persistence;
using Application.Models;
using CoreKernel.Functional.Results;
using CoreKernel.Messaging.Commands;
using Domain.AggregateRoots;
using Domain.Errors;
using Domain.Identifiers;
using Domain.ValueObjects;

namespace Application.Users.Commands.Login;

internal sealed class LoginUserCommandHandler(
    IRepository<User, UserId> repository,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ITokenProvider tokenProvider)
    : ICommandHandler<LoginUserCommand, AuthResultModel>
{
    private readonly IRepository<User, UserId> _repository = repository;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IPasswordHasher _passwordHasher = passwordHasher;
    private readonly ITokenProvider _tokenProvider = tokenProvider;
    
    public async Task<Result<AuthResultModel>> Handle(LoginUserCommand request, CancellationToken cancellationToken)
    {
        var email = Email.Create(request.Email);
        if (email.IsFailure)
        {
            return Result.Failure<AuthResultModel>(email.Error);
        }
        
        var user = await _repository.FirstOrDefaultAsync(u => u.Email == email.Value, cancellationToken);

        if (user is null)
        {
            return Result.Failure<AuthResultModel>(DomainErrors.User.UserNotFound);
        }
        
        var verified = _passwordHasher.Verify(request.Password, user.PasswordHash);

        if (!verified)
        {
            return Result.Failure<AuthResultModel>(DomainErrors.User.UserNotFound);
        }
        
        var (accessToken, refreshToken) = CreateTokens(user);

        await _repository.AddAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CreateResponse(user, accessToken, refreshToken);
    }

    /// <summary>
    /// Creates access and refresh token and adds refresh token to User
    /// </summary>
    /// <param name="user"></param>
    /// <returns></returns>
    private (string accessToken, string refreshToken) CreateTokens(User user)
    {
        var accessToken = _tokenProvider.GenerateAccessToken(user.Id.Value, user.UserName.Value, user.Email.Value, "");
        var refreshTokenValue = _tokenProvider.GenerateRefreshToken();

        user.AddRefreshToken(refreshTokenValue, _tokenProvider.RefreshTokenExpirationDays);

        return (accessToken, refreshTokenValue);
    }

    /// <summary>
    /// Converts a user entity into a user model.
    /// </summary>
    /// <param name="user">The user entity to convert.</param>
    /// <param name="accessToken">The Access Token.</param>
    /// <param name="refreshToken">The Refresh Token.</param>
    /// <returns>A user model representing the user entity.</returns>
    private AuthResultModel CreateResponse(User user, string accessToken, string refreshToken)
    {
        var userModel = new UserModel
        {
            Id = user.Id.Value,
            UserName = user.UserName.Value,
            Email = user.Email.Value,
            FullName = user.FullName,
            CreatedBy = user.CreatedBy,
            CreatedOn = user.CreatedOn.UtcDateTime,
            UpdatedBy = user.LastModifiedBy,
            UpdatedOn = user.LastModifiedOn.UtcDateTime,
            IsDeleted = user.IsDeleted
        };

        var expiresAt = DateTime.UtcNow.AddMinutes(_tokenProvider.AccessTokenExpirationMinutes);

        return new AuthResultModel(accessToken, refreshToken, expiresAt, userModel);
    }
}