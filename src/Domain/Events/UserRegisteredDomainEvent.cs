using CoreKernel.Messaging.Events;
using Domain.Identifiers;

namespace Domain.Events;

public class UserRegisteredDomainEvent : IDomainEvent
{
    public Guid Id { get; init; }
    public Guid CorrelationId { get; init; }
    public DateTime TimeStamp { get; init; } = DateTime.UtcNow;

    public UserId UserId { get; init; } = UserId.New();
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
}