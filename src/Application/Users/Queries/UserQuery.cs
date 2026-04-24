using Application.Models;
using CoreKernel.Messaging.Queries;

namespace Application.Users.Queries;

public record UserQuery : IQuery<UserModel>
{
    public Guid? UserId { get; init; }
    
    public string? UserName { get; init; }
    
    public string? Email { get; init; }
}