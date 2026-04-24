using Application.Common.Abstractions.Identity;
using Application.Common.Abstractions.Persistence;
using Application.Common.Abstractions.Tracing;
using CoreKernel.DomainMarkers.Auditing;
using CoreKernel.DomainMarkers.SoftDeletion;
using CoreKernel.DomainMarkers.Tracing;
using CoreKernel.Primitives.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Persistence;

public sealed class UnitOfWork(
    ApplicationDbContext appDbContext,
    ICurrentUser userContext,
    ITraceContext traceContext,
    IMediator mediator)
    : IUnitOfWork
{
    private readonly ApplicationDbContext _appDbContext = appDbContext;
    private readonly ICurrentUser _userContext = userContext;
    private readonly ITraceContext _traceContext = traceContext;
    private readonly IMediator _mediator = mediator;

    #region Public Methods

    /// <summary>
    /// Custom SaveChanges method on top of the SaveChanges of EFCore
    /// Handles Update of Auditable Entites before saving changes to DB
    /// </summary>
    /// <param name="cancellationToken">A CancellationToken to observe while waiting for the task to complete.</param>
    /// <returns>A task that represents the asynchronous save operation. The task result contains the number of state entries written to the database.</returns>
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        UpdateAuditableEntities();
        UpdateTimeStampedEntities();
        HandleSoftDelete();

        var result =  await _appDbContext.SaveChangesAsync(cancellationToken);
        
        await DispatchDomainEvents(cancellationToken);
        return result;
    }

    /// <summary>
    /// Asynchronously begins a new database transaction.
    /// </summary>
    /// <param name="cancellationToken">A CancellationToken to observe while waiting for the task to complete.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task BeginTransactionAsync(CancellationToken cancellationToken)
    {
        await _appDbContext
            .Database
            .BeginTransactionAsync(cancellationToken);
    }

    /// <summary>
    /// Disposes the context and releases all resources used by the UnitOfWork.
    /// </summary>
    public void Dispose()
    {
        _appDbContext.Dispose();
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// To set Auditable Properties of the Auditable Entities
    /// Using ChangeTracker of EF Core
    /// </summary>
    private void UpdateAuditableEntities()
    {
        var currentUser = _userContext.UserName;

        if (string.IsNullOrWhiteSpace(currentUser))
            throw new InvalidOperationException(
                "ICurrentUser.UserName is blank. " +
                "Ensure the HTTP pipeline resolves claims correctly, or call " +
                "ICurrentUserSetter.SetProcessName() / SetFromRegistration() " +
                "before any repository write in background jobs and event consumers.");

        var entities = _appDbContext.ChangeTracker.Entries<IAuditable>();

        foreach (var entity in entities)
        {
            if (entity.State == EntityState.Added)
            {
                entity
                    .Property(x => x.CreatedBy)
                    .CurrentValue = currentUser;
            }

            if (entity.State is EntityState.Added or EntityState.Modified)
            {
                entity
                    .Property(x => x.LastModifiedBy)
                    .CurrentValue = currentUser;
            }
        }
    }

    /// <summary>
    /// Sets CreatedOn / LastModifiedOn on ITimeStamped entities via the ChangeTracker.
    /// </summary>
    private void UpdateTimeStampedEntities()
    {
        var now = DateTimeOffset.UtcNow;
        var entities = _appDbContext.ChangeTracker.Entries<ITimeStamped>();

        foreach (var entity in entities)
        {
            if (entity.State == EntityState.Added)
            {
                entity
                    .Property(x => x.CreatedOn)
                    .CurrentValue = now;
            }

            if (entity.State is EntityState.Added or EntityState.Modified)
            {
                entity
                    .Property(x => x.LastModifiedOn)
                    .CurrentValue = now;
            }
        }
    }

    /// <summary>
    /// To set SoftDelete Property of the SoftDeletable Entities
    /// </summary>
    private void HandleSoftDelete()
    {
        var currentUser = _userContext.UserName;

        if (string.IsNullOrWhiteSpace(currentUser))
            throw new InvalidOperationException(
                "ICurrentUser.UserName is blank. " +
                "Ensure the HTTP pipeline resolves claims correctly, or call " +
                "ICurrentUserSetter.SetProcessName() / SetFromRegistration() " +
                "before any repository write in background jobs and event consumers.");

        var entities = _appDbContext.ChangeTracker.Entries<ISoftDeletable>();

        foreach (var entity in entities)
        {
            switch (entity.State)
            {
                case EntityState.Deleted:
                    entity.State = EntityState.Modified;

                    entity
                        .Property(x => x.IsDeleted)
                        .CurrentValue = true;

                    entity
                        .Property(x => x.DeletedOn)
                        .CurrentValue = DateTimeOffset.Now;

                    entity
                        .Property(x => x.DeletedBy)
                        .CurrentValue = currentUser!;
                    break;

                case EntityState.Added:
                    entity
                        .Property(x => x.IsDeleted)
                        .CurrentValue = false;
                    break;

                case EntityState.Detached:
                case EntityState.Unchanged:
                case EntityState.Modified:
                    break;

                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }

    /// <summary>
    /// Dispatches Domain Events to the Messaging System
    /// </summary>
    private async Task DispatchDomainEvents(CancellationToken cancellationToken = default)
    {
        var domainEvents = _appDbContext
                                .ChangeTracker
                                .Entries<AggregateRoot<Guid>>()
                                .Select(entry => entry.Entity)
                                .SelectMany(entity =>
                                {
                                    var domainEvents = entity.GetDomainEvents();
                                    entity.ClearDomainEvents();
                                    return domainEvents;
                                })
                                .ToList();

        foreach (var domainEvent in domainEvents)
        {
            await _mediator.Publish(domainEvent, cancellationToken);
        }
    }

    #endregion
}