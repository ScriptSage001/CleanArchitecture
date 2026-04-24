using Application.Common.Abstractions.Authentication;
using Application.Common.Abstractions.Identity;
using Application.Common.Abstractions.Persistence;
using Application.Common.Abstractions.Tracing;
using Application.Models;
using CoreKernel.Functional.Results;
using CoreKernel.Messaging.Commands;
using Domain.AggregateRoots;
using Domain.Errors;
using Domain.Identifiers;
using Domain.ValueObjects;

namespace Application.Users.Commands.Register;

/// <summary>
/// Handles the registration of a new user by validating the request, creating the user entity, 
/// and saving it to the repository.
/// </summary>
/// <param name="repository">The repository for accessing and managing user data.</param>
/// <param name="unitOfWork">The unit of work for managing transactions.</param>
/// <param name="passwordHasher">The service for hashing user passwords.</param>
public class RegisterUserCommandHandler(
    IRepository<User, UserId> repository,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ITokenProvider tokenProvider,
    ITraceContext traceContext,
    ICurrentUserSetter userContext)
    : ICommandHandler<RegisterUserCommand, AuthResultModel>
{
    private readonly IRepository<User, UserId> _repository = repository;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IPasswordHasher _passwordHasher = passwordHasher;
    private readonly ITokenProvider _tokenProvider = tokenProvider;
    private readonly ITraceContext _traceContext = traceContext;
    private readonly ICurrentUserSetter _userContext = userContext;

    /// <summary>
    /// Handles the registration command by validating the request, creating a user, 
    /// and returning the created user model.
    /// </summary>
    /// <param name="request">The command containing user registration details.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A result containing the created user model or an error.</returns>
    public async Task<Result<AuthResultModel>> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var validationResult = await ValidateRequest(request, cancellationToken);
        if (validationResult.IsFailure)
        {
            return Result.Failure<AuthResultModel>(validationResult.Error);
        }

        var user = CreateUser(request);
        var (accessToken, refreshToken) = CreateTokens(user);

        _userContext.SetFromRegistration(user.Id.ToString(), user.Email.ToString()!, user.UserName.ToString()!);
        await _repository.AddAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        
        return CreateResponse(user, accessToken, refreshToken);
    }

    /// <summary>
    /// Validates the registration request by checking for existing users and validating 
    /// the email and username.
    /// </summary>
    /// <param name="request">The command containing user registration details.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A result indicating success or failure of the validation.</returns>
    private async Task<Result> ValidateRequest(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var email = Email.Create(request.Email);
        if (email.IsFailure)
        {
            return Result.Failure(email.Error);
        }

        var userName = UserName.Create(request.UserName);
        if (userName.IsFailure)
        {
            return Result.Failure(userName.Error);
        }
        
        var userExists = await _repository
                                .ExistsAsync(
                                    u =>
                                        u.Email == email.Value ||
                                        u.UserName == userName.Value,
                                    cancellationToken);
        if (userExists)
        {
            return Result.Failure(DomainErrors.User.UserNameOrEmailAlreadyInUse);
        }

        return Result.Success();
    }

    /// <summary>
    /// Creates a new user entity based on the registration request.
    /// </summary>
    /// <param name="request">The command containing user registration details.</param>
    /// <returns>The created user entity.</returns>
    private User CreateUser(RegisterUserCommand request)
    {
        var email = Email.Create(request.Email).Value;
        var userName = UserName.Create(request.UserName).Value;

        var user = User.Create(
            userName: userName,
            email: email,
            fullName: request.FullName,
            passwordHash: _passwordHasher.Hash(request.Password),
            correlationId: _traceContext.CorrelationId);

        return user;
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