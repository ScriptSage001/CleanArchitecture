using CoreKernel.Messaging.Events;

namespace Application.Contracts.Events;

public record UserRegisteredIntegrationEvent : IEvent
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public Guid CorrelationId { get; init; }
    public DateTime TimeStamp { get; init; }
}