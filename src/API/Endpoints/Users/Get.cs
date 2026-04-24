using API.Extensions;
using Application.Models;
using Application.Users.Queries;
using MediatR;

namespace API.Endpoints.Users;

/// <summary>
/// Defines the Minimal API Get endpoints for the User entity.
/// </summary>
public class Get : IEndpoint<UsersGroup>
{
    #region Public Endpoints
    
    /// <summary>
    /// Maps the HTTP Get endpoints for the User entity.
    /// </summary>
    /// <param name="app"></param>
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/{userId:guid}", GetUserByIdAsync)
                        .RequireAuthorization()
                        .WithName(nameof(GetUserByIdAsync))
                        .WithSummary("Fetch an user by id.")
                        .WithDescription("Fetch an user by id.")
                        .Produces<UserModel>(StatusCodes.Status200OK)
                        .ProducesProblem(StatusCodes.Status404NotFound)
                        .ProducesProblem(StatusCodes.Status500InternalServerError);
        
        app.MapGet("/email/{email}", GetUserByEmailAsync)
                        .RequireAuthorization()
                        .WithName(nameof(GetUserByEmailAsync))
                        .WithSummary("Fetch an user by email.")
                        .WithDescription("Fetch an user by email.")
                        .Produces<UserModel>(StatusCodes.Status200OK)
                        .ProducesProblem(StatusCodes.Status404NotFound)
                        .ProducesProblem(StatusCodes.Status500InternalServerError);
        
        app.MapGet("/username/{userName}", GetUserByUserNameAsync)
                        .RequireAuthorization()
                        .WithName(nameof(GetUserByUserNameAsync))
                        .WithSummary("Fetch an user by username.")
                        .WithDescription("Fetch an user by username.")
                        .Produces<UserModel>(StatusCodes.Status200OK)
                        .ProducesProblem(StatusCodes.Status404NotFound)
                        .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
    
    #endregion
    
    #region Private Methods
    
    /// <summary>
    /// Handles the HTTP Get request to fetch a user by their ID.
    /// </summary>
    /// <param name="userId"></param>
    /// <param name="mediator"></param>
    /// <param name="token"></param>
    /// <returns></returns>
    private static async Task<IResult> GetUserByIdAsync(Guid userId, IMediator mediator, CancellationToken token)
    {
        var query = new UserQuery
        {
            UserId = userId
        };
        
        var result = await mediator.Send(query, token);
        return result.ToHttpResult();
    }

    /// <summary>
    /// Handles the HTTP Get request to fetch a user by their email.
    /// </summary>
    /// <param name="email"></param>
    /// <param name="mediator"></param>
    /// <param name="token"></param>
    /// <returns></returns>
    private static async Task<IResult> GetUserByEmailAsync(string email, IMediator mediator, CancellationToken token)
    {
        var query = new UserQuery
        {
            Email = email
        };
        
        var result = await mediator.Send(query, token);
        return result.ToHttpResult();
    }
    
    /// <summary>
    /// Handles the HTTP Get request to fetch a user by their username.
    /// </summary>
    /// <param name="userName"></param>
    /// <param name="mediator"></param>
    /// <param name="token"></param>
    /// <returns></returns>
    private static async Task<IResult> GetUserByUserNameAsync(string userName, IMediator mediator, CancellationToken token)
    {
        var query = new UserQuery
        {
            UserName = userName
        };
        
        var result = await mediator.Send(query, token);
        return result.ToHttpResult();
    }
    
    #endregion
}