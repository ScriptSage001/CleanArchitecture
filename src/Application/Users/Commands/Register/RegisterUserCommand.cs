using Application.Models;
using CoreKernel.Messaging.Commands;

namespace Application.Users.Commands.Register;

public sealed record RegisterUserCommand : ICommand<AuthResultModel>
{
    public required string UserName { get; init; }
    
    public required string Email { get; init; }
    
    public required string FullName { get; init; }
    
    public required string Password { get; init; }
    
    public required string ConfirmPassword { get; init; }
}