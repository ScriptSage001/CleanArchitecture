using Application.Common.Abstractions.Persistence;
using Application.Models;
using CoreKernel.Functional.Results;
using CoreKernel.Messaging.Queries;
using Domain.AggregateRoots;
using Domain.Identifiers;
using Domain.ValueObjects;
using DomainErrors = Domain.Errors.DomainErrors;

namespace Application.Users.Queries;

/// <summary>
/// Handles user queries and retrieves user data based on the provided query parameters.
/// </summary>
/// <param name="repository">The repository for accessing user data.</param>
public class UserQueryHandler(IRepository<User, UserId> repository)
    : IQueryHandler<UserQuery, UserModel>
{
    private readonly IRepository<User, UserId> _repository = repository;

    /// <summary>
    /// Handles the user query and retrieves a list of user models based on the query parameters.
    /// </summary>
    /// <param name="request">The user query containing filter criteria.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A result containing a list of user models.</returns>
    public async Task<Result<UserModel>> Handle(UserQuery request, CancellationToken cancellationToken)
    {
        User? user;
        // Filter by UserId if provided
        if (request.UserId.HasValue)
        {
            var userId = UserId.From(request.UserId.Value);
            user = await _repository.GetByIdAsync(userId, cancellationToken);
        }
        // Filter by UserName if provided
        else if (!string.IsNullOrWhiteSpace(request.UserName))
        {
            var userName = UserName.Create(request.UserName);
            if (userName.IsFailure)
            {
                return Result.Failure<UserModel>(userName.Error);
            }
            
            user = await _repository.FirstOrDefaultAsync(u => u.UserName == userName.Value, cancellationToken);
        }
        // Filter by Email if provided
        else if (!string.IsNullOrWhiteSpace(request.Email))
        {
            var email = Email.Create(request.Email);
            if (email.IsFailure)
            {
                return Result.Failure<UserModel>(email.Error);
            }

            user = await _repository.FirstOrDefaultAsync(u => u.Email == email.Value, cancellationToken);
        }
        else
        {
            user = null;
        }

        if (user == null) 
        {
            return Result.Failure<UserModel>(DomainErrors.User.UserNotFound);
        }

        // Convert the retrieved user entities to user models
        return CreateUserModel(user);
    }

    /// <summary>
    /// Creates a UserModel from a User entity.
    /// </summary>
    /// <param name="user">The user entity to convert.</param>
    /// <returns>A UserModel representing the user entity.</returns>
    private static UserModel CreateUserModel(User user)
    {
        return new UserModel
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
    }
}