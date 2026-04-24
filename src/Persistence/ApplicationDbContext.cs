using CoreKernel.Primitives.ValueObjects;
using Domain.AggregateRoots;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Persistence.Constants;
using Persistence.ValueConverters;

namespace Persistence;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        modelBuilder.HasDefaultSchema(Schemas.Default);
        base.OnModelCreating(modelBuilder);
    }

    /// <summary>
    /// Configures model-building conventions to automatically apply
    /// <see cref="StronglyTypedIdConverter{TId}"/> for every property whose
    /// CLR type inherits from <see cref="StronglyTypedId{TValue}"/>.
    /// This eliminates the need to call HasConversion in each entity configuration.
    /// </summary>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        // Automatically map all StronglyTypedId<Guid> subclasses to Guid columns.
        // EF Core will scan entity properties and apply this converter where the
        // property type is assignable to StronglyTypedId<Guid>.
        configurationBuilder.Properties<Guid>(); // ensures Guid columns stay as Guid (no-op, but explicit)

        // Register converter for each known StronglyTypedId type
        RegisterStronglyTypedIdConverters(configurationBuilder);
    }

    private static void RegisterStronglyTypedIdConverters(ModelConfigurationBuilder builder)
    {
        // Scan the Core assembly for all StronglyTypedId<Guid> subclasses and register them
        var stronglyTypedIdTypes = typeof(Domain.Identifiers.UserId).Assembly
            .GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false }
                     && IsStronglyTypedIdOfGuid(t));

        foreach (var idType in stronglyTypedIdTypes)
        {
            var converterType = typeof(StronglyTypedIdConverter<>).MakeGenericType(idType);
            var converter = (ValueConverter)Activator.CreateInstance(converterType)!;
            builder.Properties(idType).HaveConversion(converterType);
        }
    }

    private static bool IsStronglyTypedIdOfGuid(Type type)
    {
        var current = type.BaseType;
        while (current != null && current != typeof(object))
        {
            if (current.IsGenericType
                && current.GetGenericTypeDefinition() == typeof(StronglyTypedId<>)
                && current.GetGenericArguments()[0] == typeof(Guid))
            {
                return true;
            }
            current = current.BaseType;
        }
        return false;
    }
}