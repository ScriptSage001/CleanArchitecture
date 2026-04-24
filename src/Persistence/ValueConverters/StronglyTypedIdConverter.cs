using CoreKernel.Primitives.ValueObjects;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Persistence.ValueConverters;

/// <summary>
/// Generic EF Core value converter for any <see cref="StronglyTypedId{TValue}"/> 
/// backed by a <see cref="Guid"/>. Allows EF Core to map strongly typed IDs
/// transparently to/from their underlying Guid column.
/// </summary>
/// <typeparam name="TId">The strongly typed ID class.</typeparam>
public sealed class StronglyTypedIdConverter<TId> : ValueConverter<TId, Guid>
    where TId : StronglyTypedId<Guid>
{
    public StronglyTypedIdConverter()
        : base(
            id => id.Value,
            value => (TId)Activator.CreateInstance(typeof(TId), value)!)
    {
    }
}