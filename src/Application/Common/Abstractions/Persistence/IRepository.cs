using Application.Common.Models;
using CoreKernel.Primitives.Entities;
using System.Linq.Expressions;

namespace Application.Common.Abstractions.Persistence;

/// <summary>
/// Generic repository contract for entities.
/// Covers: single-entity lookups, filtered queries, pagination, projections,
/// existence checks, counting, add/update/delete (single and bulk), and
/// raw-SQL / stored-procedure escape hatches.
/// </summary>
/// <typeparam name="T">Domain entity that inherits <see cref="Entity<>"/>.</typeparam>
/// <typeparam name="TId">Domain entity Identifier type.</typeparam>
public interface IRepository<T, TId> where T : Entity<TId> where TId : notnull
{
    #region Single-entity retrieval

    /// <summary>
    /// Returns the entity with the given primary key, or null.
    /// </summary>
    T? GetById(TId id);

    /// <inheritdoc cref="GetById"/>
    Task<T?> GetByIdAsync(TId id, CancellationToken ct = default);

    /// <summary>
    /// Returns the first entity matching <paramref name="predicate"/>, or null.
    /// </summary>
    T? FirstOrDefault(Expression<Func<T, bool>> predicate);

    /// <inheritdoc cref="FirstOrDefault"/>
    Task<T?> FirstOrDefaultAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken ct = default);

    /// <summary>
    /// Returns a single entity matching <paramref name="predicate"/>.
    /// Throws if zero or more than one match is found.
    /// </summary>
    T Single(Expression<Func<T, bool>> predicate);

    /// <inheritdoc cref="Single"/>
    Task<T> SingleAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken ct = default);

    #endregion Single-entity retrieval

    #region Collection retrieval

    /// <summary>
    /// Returns every entity in the table (use with care on large sets).
    /// </summary>
    IReadOnlyList<T> GetAll();

    /// <inheritdoc cref="GetAll"/>
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default);

    /// <summary>
    /// Returns all entities matching <paramref name="predicate"/>.
    /// </summary>
    IReadOnlyList<T> Find(Expression<Func<T, bool>> predicate);

    /// <inheritdoc cref="Find"/>
    Task<IReadOnlyList<T>> FindAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken ct = default);

    #endregion Collection retrieval

    #region Queryable – advanced composition

    /// <summary>
    /// Exposes the raw <see cref="IQueryable{T}"/> so callers can build
    /// arbitrarily complex queries (joins, groupings, sub-queries) before
    /// materialisation. Use with caution: callers take ownership of the query.
    /// </summary>
    IQueryable<T> Query();

    /// <summary>
    /// Same as <see cref="Query"/> but applies <c>AsNoTracking()</c> for
    /// read-only scenarios, reducing memory pressure.
    /// </summary>
    IQueryable<T> QueryNoTracking();

    #endregion Queryable – advanced composition

    #region Projection

    /// <summary>
    /// Projects entities to <typeparamref name="TResult"/> server-side, so
    /// only the mapped columns are fetched.
    /// </summary>
    Task<IReadOnlyList<TResult>> SelectAsync<TResult>(
        Expression<Func<T, TResult>> selector,
        CancellationToken ct = default);

    /// <summary>
    /// Filtered projection — combines a WHERE clause with a SELECT projection
    /// in a single round-trip.
    /// </summary>
    Task<IReadOnlyList<TResult>> SelectAsync<TResult>(
        Expression<Func<T, bool>> predicate,
        Expression<Func<T, TResult>> selector,
        CancellationToken ct = default);

    #endregion Projection

    #region Pagination

    /// <summary>
    /// Returns a single page of results sorted by <paramref name="orderBy"/>.
    /// </summary>
    Task<PagedResult<T>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        Expression<Func<T, bool>>? predicate = null,
        Expression<Func<T, object>>? orderBy = null,
        bool ascending = true,
        CancellationToken ct = default);

    #endregion Pagination

    #region Existence / counting

    /// <summary>
    /// Returns true if any entity matches <paramref name="predicate"/>.
    /// </summary>
    bool Exists(Expression<Func<T, bool>> predicate);

    /// <inheritdoc cref="Exists"/>
    Task<bool> ExistsAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken ct = default);

    /// <summary>
    /// Returns the total row count for this entity type.
    /// </summary>
    int Count();

    /// <inheritdoc cref="Count"/>
    Task<int> CountAsync(CancellationToken ct = default);

    /// <summary>
    /// Returns the count of entities matching <paramref name="predicate"/>.
    /// </summary>
    int Count(Expression<Func<T, bool>> predicate);

    /// <inheritdoc cref="Count(Expression{Func{T,bool}})"/>
    Task<int> CountAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken ct = default);

    #endregion Existence / counting

    #region Mutations – single entity

    /// <summary>
    /// Adds a new entity and returns the tracked instance.
    /// </summary>
    T Add(T entity);

    /// <inheritdoc cref="Add"/>
    Task<T> AddAsync(T entity, CancellationToken ct = default);

    /// <summary>
    /// Marks an entity as modified; all scalar properties will be updated.
    /// </summary>
    void Update(T entity);

    /// <summary>
    /// Partially updates only the properties specified in
    /// <paramref name="updatedProperties"/>, leaving all others untouched.
    /// </summary>
    void UpdatePartial(T entity, params Expression<Func<T, object>>[] updatedProperties);

    /// <summary>
    /// Removes the entity from the store.
    /// </summary>
    void Delete(T entity);

    /// <summary>
    /// Removes the entity identified by <paramref name="id"/>.
    /// </summary>
    void DeleteById(TId id);

    #endregion Mutations – single entity

    #region Mutations – bulk

    /// <summary>
    /// Adds a collection of entities in a single batch.
    /// </summary>
    void AddRange(IEnumerable<T> entities);

    /// <inheritdoc cref="AddRange"/>
    Task AddRangeAsync(IEnumerable<T> entities, CancellationToken ct = default);

    /// <summary>
    /// Updates a collection of entities.
    /// </summary>
    void UpdateRange(IEnumerable<T> entities);

    /// <summary>
    /// Removes a collection of entities.
    /// </summary>
    void DeleteRange(IEnumerable<T> entities);

    /// <summary>
    /// Bulk-deletes all rows matching <paramref name="predicate"/> using
    /// EF Core's <c>ExecuteDeleteAsync</c> (single SQL DELETE, no tracking).
    /// Returns the number of rows affected.
    /// </summary>
    Task<int> DeleteWhereAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken ct = default);

    #endregion Mutations – bulk

    #region Unit-of-Work coordination

    /// <summary>
    /// Persists all pending changes tracked by the underlying
    /// <c>DbContext</c>. Call once per logical unit-of-work after combining
    /// multiple repository operations.
    /// </summary>
    int SaveChanges();

    /// <inheritdoc cref="SaveChanges"/>
    Task<int> SaveChangesAsync(CancellationToken ct = default);

    #endregion Unit-of-Work coordination

    #region Raw SQL escape hatches

    /// <summary>
    /// Executes a raw SQL query that returns entities. The result is tracked
    /// unless <c>AsNoTracking()</c> is applied to the returned queryable.
    /// </summary>
    IQueryable<T> FromSqlRaw(string sql, params object[] parameters);

    /// <summary>
    /// Executes a raw non-query SQL statement (e.g. a stored procedure call).
    /// Returns the number of rows affected.
    /// </summary>
    Task<int> ExecuteSqlRawAsync(string sql, CancellationToken ct = default, params object[] parameters);

    #endregion Raw SQL escape hatches
}