namespace Application.Common.Abstractions;

public interface IEmailService
{
    Task SendWelcomeEmailAsync(string email, string name);
}