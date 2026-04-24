using Application.Common.Abstractions.Persistence;
using Application.Common.Models;
using CoreKernel.Primitives.Entities;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Persistence.Repositories;

/// <summary>
/// Base repository class that implements the IRepository interface.
/// </summary>
/// <typeparam name="T"></typeparam>
public abstract class BaseRepository<T, TId> : IRepository<T, TId> where T : Entity<TId> where TId : notnull
{
    private readonly ApplicationDbContext _context;
    private readonly DbSet<T> _dbSet;

    /// <summary>
    /// Initializes a new instance of the <see cref="BaseRepository{T, TId}"/> class.
    /// </summary>
    /// <param name="context"></param>
    protected BaseRepository(ApplicationDbContext context)
    { 
        _context = context;
        _dbSet = _context.Set<T>();
    }

    #region Single-entity retrieval

    /// <inheritdoc/>
    public virtual T? GetById(TId id) =>
        _dbSet.Find(id);

    /// <inheritdoc/>
    public virtual async Task<T?> GetByIdAsync(TId id, CancellationToken ct = default) =>
        await _dbSet.FindAsync([id], ct);

    /// <inheritdoc/>
    public virtual T? FirstOrDefault(Expression<Func<T, bool>> predicate) =>
        _dbSet.FirstOrDefault(predicate);

    /// <inheritdoc/>
    public virtual async Task<T?> FirstOrDefaultAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken ct = default) =>
        await _dbSet.FirstOrDefaultAsync(predicate, ct);

    /// <inheritdoc/>
    public virtual T Single(Expression<Func<T, bool>> predicate) =>
        _dbSet.Single(predicate);

    /// <inheritdoc/>
    public virtual async Task<T> SingleAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken ct = default) =>
        await _dbSet.SingleAsync(predicate, ct);

    #endregion Single-entity retrieval

    #region Collection retrieval

    /// <inheritdoc/>
    public virtual IReadOnlyList<T> GetAll() =>
        [.. _dbSet];

    /// <inheritdoc/>
    public virtual async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default) =>
        await _dbSet.ToListAsync(ct);

    /// <inheritdoc/>
    public virtual IReadOnlyList<T> Find(Expression<Func<T, bool>> predicate) =>
        [.. _dbSet.Where(predicate)];

    /// <inheritdoc/>
    public virtual async Task<IReadOnlyList<T>> FindAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken ct = default) =>
        await _dbSet.Where(predicate).ToListAsync(ct);

    #endregion Collection retrieval

    #region Queryable – advanced composition

    /// <inheritdoc/>
    public virtual IQueryable<T> Query() => _dbSet;

    /// <inheritdoc/>
    public virtual IQueryable<T> QueryNoTracking() => _dbSet.AsNoTracking();

    #endregion Queryable – advanced composition

    #region Projection

    /// <inheritdoc/>
    public virtual async Task<IReadOnlyList<TResult>> SelectAsync<TResult>(
        Expression<Func<T, TResult>> selector,
        CancellationToken ct = default) =>
        await _dbSet.AsNoTracking().Select(selector).ToListAsync(ct);

    /// <inheritdoc/>
    public virtual async Task<IReadOnlyList<TResult>> SelectAsync<TResult>(
        Expression<Func<T, bool>> predicate,
        Expression<Func<T, TResult>> selector,
        CancellationToken ct = default) =>
        await _dbSet.AsNoTracking().Where(predicate).Select(selector).ToListAsync(ct);

    #endregion Projection

    #region Pagination

    /// <inheritdoc/>
    public virtual async Task<PagedResult<T>> GetPagedAsync(
        int pageNumber,
        int pageSize,
        Expression<Func<T, bool>>? predicate = null,
        Expression<Func<T, object>>? orderBy = null,
        bool ascending = true,
        CancellationToken ct = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pageNumber, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);

        IQueryable<T> query = _dbSet.AsNoTracking();

        if (predicate is not null)
            query = query.Where(predicate);

        // Count before paging — EF translates this to SELECT COUNT(*).
        var totalCount = await query.LongCountAsync(ct);

        if (orderBy is not null)
            query = ascending ? query.OrderBy(orderBy) : query.OrderByDescending(orderBy);

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<T>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    #endregion Pagination

    #region Existence / counting

    /// <inheritdoc/>
    public virtual bool Exists(Expression<Func<T, bool>> predicate) =>
        _dbSet.Any(predicate);

    /// <inheritdoc/>
    public virtual async Task<bool> ExistsAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken ct = default) =>
        await _dbSet.AnyAsync(predicate, ct);

    /// <inheritdoc/>
    public virtual int Count() => _dbSet.Count();

    /// <inheritdoc/>
    public virtual async Task<int> CountAsync(CancellationToken ct = default) =>
        await _dbSet.CountAsync(ct);

    /// <inheritdoc/>
    public virtual int Count(Expression<Func<T, bool>> predicate) =>
        _dbSet.Count(predicate);

    /// <inheritdoc/>
    public virtual async Task<int> CountAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken ct = default) =>
        await _dbSet.CountAsync(predicate, ct);

    #endregion Existence / counting

    #region Mutations – single entity

    /// <inheritdoc/>
    public virtual T Add(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        return _dbSet.Add(entity).Entity;
    }

    /// <inheritdoc/>
    public virtual async Task<T> AddAsync(T entity, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(entity);
        var entry = await _dbSet.AddAsync(entity, ct);
        return entry.Entity;
    }

    /// <inheritdoc/>
    public virtual void Update(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        // If the entity is already tracked, EF will detect changes automatically.
        // If it comes from outside the context (e.g. detached DTO-mapped entity),
        // we attach it and mark as Modified so every scalar property is sent.
        if (_context.Entry(entity).State == EntityState.Detached)
            _dbSet.Attach(entity);

        _context.Entry(entity).State = EntityState.Modified;
    }

    /// <inheritdoc/>
    public virtual void UpdatePartial(
        T entity,
        params Expression<Func<T, object>>[] updatedProperties)
    {
        ArgumentNullException.ThrowIfNull(entity);
        if (updatedProperties.Length == 0) return;

        // Attach without marking the whole entity as modified.
        var entry = _context.Entry(entity);
        if (entry.State == EntityState.Detached)
            _dbSet.Attach(entity);

        // Mark only the requested properties.
        foreach (var property in updatedProperties)
            entry.Property(property).IsModified = true;
    }

    /// <inheritdoc/>
    public virtual void Delete(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        // Re-attach if detached so EF knows which row to delete.
        if (_context.Entry(entity).State == EntityState.Detached)
            _dbSet.Attach(entity);

        _dbSet.Remove(entity);
    }

    /// <inheritdoc/>
    public virtual void DeleteById(TId id)
    {
        var entity = GetById(id)
            ?? throw new KeyNotFoundException($"Entity of type '{typeof(T).Name}' with id '{id}' was not found.");

        Delete(entity);
    }

    #endregion Mutations – single entity

    #region Mutations – bulk

    /// <inheritdoc/>
    public virtual void AddRange(IEnumerable<T> entities) =>
        _dbSet.AddRange(entities);

    /// <inheritdoc/>
    public virtual async Task AddRangeAsync(
        IEnumerable<T> entities,
        CancellationToken ct = default) =>
        await _dbSet.AddRangeAsync(entities, ct);

    /// <inheritdoc/>
    public virtual void UpdateRange(IEnumerable<T> entities) =>
        _dbSet.UpdateRange(entities);

    /// <inheritdoc/>
    public virtual void DeleteRange(IEnumerable<T> entities) =>
        _dbSet.RemoveRange(entities);

    /// <inheritdoc/>
    public virtual async Task<int> DeleteWhereAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken ct = default) =>
        await _dbSet.Where(predicate).ExecuteDeleteAsync(ct); // Does NOT invoke SaveChanges; changes are immediate.

    #endregion Mutations – bulk

    #region Unit-of-Work coordination

    /// <inheritdoc/>
    public virtual int SaveChanges() =>
        _context.SaveChanges();

    /// <inheritdoc/>
    public virtual async Task<int> SaveChangesAsync(CancellationToken ct = default) =>
        await _context.SaveChangesAsync(ct);

    #endregion Unit-of-Work coordination

    #region Raw SQL escape hatches

    /// <inheritdoc/>
    public virtual IQueryable<T> FromSqlRaw(string sql, params object[] parameters) =>
        _dbSet.FromSqlRaw(sql, parameters);

    /// <inheritdoc/>
    public virtual async Task<int> ExecuteSqlRawAsync(
        string sql,
        CancellationToken ct = default,
        params object[] parameters) =>
        await _context.Database.ExecuteSqlRawAsync(sql, parameters, ct);

    #endregion Raw SQL escape hatches

}