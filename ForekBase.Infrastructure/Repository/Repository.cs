
#region Using Directive
using ForekBase.Application.Common.Interfaces;
using ForekBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Infrastructure.Repository
{

    /// <summary>
    /// A generic repository implementation for managing database operations for entities.
    /// </summary>
    /// <typeparam name="T">The type of the entity managed by this repository.</typeparam>
    public class Repository<T> : IRepository<T> where T : class
    {
        private readonly ApplicationDbContext _db;
        private readonly bool _useSoftDelete;
        internal DbSet<T> dbSet;

        /// <summary>
        /// Initializes a new instance of the <see cref="Repository{T}"/> class.
        /// </summary>
        /// <param name="db">The application's database context.</param>
        /// <param name="useSoftDelete">
        /// Indicates whether soft delete is enabled for the repository.
        /// If true, entities will be soft-deleted by marking them inactive instead of being removed.
        /// </param>
        public Repository(ApplicationDbContext db, bool useSoftDelete = true)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db), "Database context cannot be null.");
            dbSet = _db.Set<T>();
            _useSoftDelete = useSoftDelete;
        }

        /// <summary>
        /// Gets the database set for a specific entity type.
        /// </summary>
        /// <typeparam name="T">The type of the entity to retrieve.</typeparam>
        /// <returns>The <see cref="DbSet{T}"/> for the specified entity type.</returns>
        internal DbSet<T> DbSet<T>() where T : class
        {
            return _db.Set<T>();
        }


        /// <summary>
        /// Retrieves a single entity that matches the specified filter criteria.
        /// </summary>
        /// <typeparam name="TEntity">The type of the entity to retrieve.</typeparam>
        /// <param name="filter">The filter expression to identify the entity.</param>
        /// <param name="selector">Optional. A projection to shape the result.</param>
        /// <param name="sort">Optional. A sorting function to order the query.</param>
        /// <param name="includes">Optional. A comma-separated list of navigation properties to include.</param>
        /// <param name="asNoTracking">Optional. Specifies whether the query should be no-tracking (default: true).</param>
        /// <param name="isDirtyRead">Optional. Indicates if a dirty read (e.g., WITH (NOLOCK)) should be performed (default: false).</param>
        /// <param name="cancellationToken">Optional. A token to observe while waiting for the task to complete.</param>
        /// <returns>A task representing the asynchronous operation, returning the entity or null if not found.</returns>
        public async Task<TEntity> GetEntityAsync<TEntity>(Expression<Func<TEntity, bool>> filter,Expression<Func<TEntity, TEntity>> selector = null,Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort = null,string includes = null,bool? asNoTracking = null,bool isDirtyRead = false,CancellationToken cancellationToken = default) where TEntity : class
        {
            IQueryable<TEntity> query = _db.Set<TEntity>();

            if (asNoTracking ?? true)
                query = query.AsNoTracking();

            if (isDirtyRead)
                query = query.TagWith("WITH (NOLOCK)");

            if (!string.IsNullOrEmpty(includes))
            {
                foreach (var include in includes.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                    query = query.Include(include);
            }
            if (filter != null)
                query = query.Where(filter);

            if (sort != null)
                query = sort(query);

            return selector != null
                ? await query.Select(selector).FirstOrDefaultAsync(cancellationToken)
                : await query.FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<ICollection<TEntity>> GetAllAsync<TEntity>(Expression<Func<TEntity, bool>> filter = null,Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort = null,string includes = null,bool? asNoTracking = null,bool isDirtyRead = false,CancellationToken cancellationToken = default) where TEntity : class
        {
            IQueryable<TEntity> query = _db.Set<TEntity>();

            if (asNoTracking ?? true)
                query = query.AsNoTracking();

            if (isDirtyRead)
                query = query.TagWith("WITH (NOLOCK)");

            if (!string.IsNullOrEmpty(includes))
            {
                foreach (var include in includes.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                    query = query.Include(include);
            }

            if (filter != null)
                query = query.Where(filter);

            if (sort != null)
                query = sort(query);

            return await query.ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Asynchronously retrieves a collection of projected results based on specified filters, includes, sorting, and tracking options.
        /// </summary>
        /// <typeparam name="TEntity">The entity type to query.</typeparam>
        /// <typeparam name="TSelect">
        /// The type of the result to project to (e.g., a string, anonymous type, or DTO).
        /// </typeparam>
        /// <param name="filter">Optional expression to filter the query (e.g., x => x.IsActive).</param>
        /// <param name="selector">
        /// Required expression to project the query result to <typeparamref name="TSelect"/> (e.g., x => x.Name).
        /// </param>
        /// <param name="sort">Optional function to apply ordering (e.g., q => q.OrderBy(x => x.DateCreated)).</param>
        /// <param name="includes">Comma-separated list of navigation properties to include (e.g., "Orders,Profile").</param>
        /// <param name="asNoTracking">If true, disables entity tracking for better read performance.</param>
        /// <param name="isDirtyRead">If true, uses "WITH (NOLOCK)" to allow dirty reads.</param>
        /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of projected data of type <typeparamref name="TSelect"/>.
        /// </returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="selector"/> is null.</exception>
        public async Task<ICollection<TSelect>> GetAllByAsync<TEntity, TSelect>(Expression<Func<TEntity, bool>> filter = null,Expression<Func<TEntity, TSelect>> selector = null,Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort = null,string includes = null,bool? asNoTracking = null,bool isDirtyRead = false,CancellationToken cancellationToken = default) where TEntity : class
        {
            if (selector == null)
                throw new ArgumentNullException(nameof(selector), "Selector must be provided to project the result.");

            IQueryable<TEntity> query = _db.Set<TEntity>();

            if (asNoTracking ?? true)
                query = query.AsNoTracking();

            if (isDirtyRead)
                query = query.TagWith("WITH (NOLOCK)");

            if (!string.IsNullOrWhiteSpace(includes))
            {
                foreach (var include in includes.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                    query = query.Include(include.Trim());
            }

            if (filter != null)
                query = query.Where(filter);

            if (sort != null)
                query = sort(query);

            var projectedQuery = query.Select(selector);

            return await projectedQuery.ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Deletes an entity, either by soft delete or hard delete.
        /// </summary>
        /// <param name="entity">The entity to delete.</param>
        /// <param name="performExistenceCheck">Optional. Indicates whether to verify the existence of the entity before deleting.</param>
        /// <param name="keyValues">Optional. Primary key values for locating the entity if existence check is enabled.</param>
        /// <param name="cancellationToken">Optional. A token to observe while waiting for the task to complete.</param>
        /// <returns>A task representing the asynchronous delete operation.</returns>
        public async Task DeleteEntityAsync(T entity,bool performExistenceCheck = true,object[] keyValues = null,CancellationToken cancellationToken = default)
        {
            if (entity == null)

                throw new ArgumentNullException(nameof(entity), "Entity cannot be null.");

            if (_useSoftDelete)
            {
                //entity.IsActive = false;

                dbSet.Update(entity);
            }
            else
            {
                if (performExistenceCheck && keyValues != null)
                {
                    var entityToDelete = await dbSet.FindAsync(keyValues, cancellationToken);

                    if (entityToDelete == null)

                        throw new KeyNotFoundException("Entity not found.");

                    dbSet.Remove(entityToDelete);
                }
                else
                {
                    dbSet.Remove(entity);
                }
            }
            await _db.SaveChangesAsync(cancellationToken);
        }
        /// <summary>
        /// Creates a new entity and saves it to the data source.
        /// </summary>
        /// <typeparam name="TEntity">The type of the entity to create.</typeparam>
        /// <param name="entity">The entity to create.</param>
        /// <param name="wherefilter">Optional. A filter to check if the entity already exists.</param>
        /// <param name="keyValues">Optional. Primary key values for locating the entity if existence check is required.</param>
        /// <param name="cancellationToken">Optional. A token to observe while waiting for the task to complete.</param>
        /// <returns>A task representing the asynchronous operation, returning the created entity.</returns>
        public async Task<TEntity> CreateEntityAsync<TEntity>(TEntity entity,Func<TEntity, Expression<Func<TEntity, bool>>> whereFilter = null,CancellationToken cancellationToken = default) where TEntity : class
        {
            if (entity == null)

                throw new ArgumentNullException(nameof(entity), "Entity cannot be null.");

            if (whereFilter != null)
            {
                var filter = whereFilter(entity);

                if (await _db.Set<TEntity>().AnyAsync(filter, cancellationToken))

                    throw new InvalidOperationException("Entity already exists.");
            }
            await _db.Set<TEntity>().AddAsync(entity, cancellationToken);

           // await _db.SaveChangesAsync(cancellationToken);

            return entity;
        }
        /// <summary>
        /// Updates an existing entity or creates it if specified.
        /// </summary>
        /// <typeparam name="TEntity">The type of the entity to update or create.</typeparam>
        /// <param name="entity">The entity to update.</param>
        /// <param name="wherefilter">Optional. A filter to locate the existing entity.</param>
        /// <param name="isOrCreate">Optional. Specifies if the entity should be created if it does not exist (default: false).</param>
        /// <param name="performDeletes">Optional. Indicates whether to delete obsolete related entities (default: true).</param>
        /// <param name="keyValues">Optional. Primary key values for locating the entity if existence check is required.</param>
        /// <param name="cancellationToken">Optional. A token to observe while waiting for the task to complete.</param>
        /// <returns>A task representing the asynchronous operation, returning the updated entity.</returns>
        public async Task<TEntity> UpdateEntityAsync<TEntity>(TEntity entity,Func<TEntity, Expression<Func<TEntity, bool>>> whereFilter = null,bool isOrCreate = false,CancellationToken cancellationToken = default) where TEntity : class
        {
            if (entity == null)

                throw new ArgumentNullException(nameof(entity), "Entity cannot be null.");

            if (whereFilter != null)
            {
                var filter = whereFilter(entity);

                var existingEntity = await _db.Set<TEntity>().FirstOrDefaultAsync(filter, cancellationToken);

                if (existingEntity != null)
                {
                    _db.Entry(existingEntity).CurrentValues.SetValues(entity);
                }
                else if (isOrCreate)
                {
                    await CreateEntityAsync(entity, null, cancellationToken);

                    return entity;
                }
                else
                {
                    throw new KeyNotFoundException("Entity not found for update.");
                }
            }
            else
            {
                _db.Set<TEntity>().Update(entity);
            }
            await _db.SaveChangesAsync(cancellationToken);
            return entity;
        }
        /// <summary>
        /// Executes a raw SQL command asynchronously.
        /// </summary>
        /// <param name="command">The SQL command to execute.</param>
        /// <param name="cancellationToken">Optional. A token to observe while waiting for the task to complete.</param>
        /// <returns>A task representing the asynchronous operation, returning the number of affected rows.</returns>
        public async Task<int> ExecuteCommandAsync(string command, CancellationToken cancellationToken = default)
        {
            return await _db.Database.ExecuteSqlRawAsync(command, cancellationToken);
        }

        /// <summary>
        /// Executes a raw SQL command synchronously.
        /// </summary>
        /// <param name="command">The SQL command to execute.</param>
        /// <returns>The number of affected rows.</returns>
        public int ExecuteCommand(string command)
        {
            return _db.Database.ExecuteSqlRaw(command);
        }

        /// <summary>
        /// Executes a raw SQL query asynchronously and retrieves a collection of entities.
        /// </summary>
        /// <typeparam name="TEntity">The type of the entities to retrieve.</typeparam>
        /// <param name="query">The SQL query to execute.</param>
        /// <param name="asNoTracking">Optional. Specifies whether the query should be no-tracking (default: true).</param>
        /// <param name="isDirtyRead">Optional. Indicates if a dirty read (e.g., WITH (NOLOCK)) should be performed (default: false).</param>
        /// <param name="cancellationToken">Optional. A token to observe while waiting for the task to complete.</param>
        /// <returns>A task representing the asynchronous operation, returning a collection of entities.</returns>
        public async Task<ICollection<TEntity>> ExecuteQueryAsync<TEntity>(string query,object[] parameters,bool? asNoTracking = null,bool isDirtyRead = false,CancellationToken cancellationToken = default) where TEntity : class
        {
            if (string.IsNullOrEmpty(query))

                throw new ArgumentException("Query cannot be null or empty.", nameof(query));

            IQueryable<TEntity> result = _db.Set<TEntity>().FromSqlRaw(query, parameters ?? Array.Empty<object>());

            if (asNoTracking ?? true)

                result = result.AsNoTracking();

            if (isDirtyRead)

                result = result.TagWith("WITH (NOLOCK)");

            return await result.ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Checks if an entity matching the specified predicate exists in the data source.
        /// </summary>
        /// <typeparam name="TEntity">The type of the entity to check.</typeparam>
        /// <param name="predicate">
        /// Optional. A filter expression to identify the entity. 
        /// If null, the method checks for the existence of any entity of the specified type.
        /// </param>
        /// <returns>
        /// A task representing the asynchronous operation, returning true if the entity exists; otherwise, false.
        /// </returns>
        public async Task<bool> DoesEntityExistAsync<TEntity>(Expression<Func<TEntity, bool>> predicate = null, CancellationToken cancellationToken = default) where TEntity : class
        {
            IQueryable<TEntity> data = _db.Set<TEntity>().AsNoTracking();

            return predicate != null
                ? await data.AnyAsync(predicate, cancellationToken)
                : await data.AnyAsync(cancellationToken);
        }

        /// <summary>
        /// Counts the entities matching the specified predicate.
        /// </summary>
        /// <typeparam name="TEntity">The type of the entity to count.</typeparam>
        /// <param name="predicate">Optional filter; null counts every entity of the type.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The number of matching entities.</returns>
        public async Task<int> CountAsync<TEntity>(Expression<Func<TEntity, bool>> predicate = null, CancellationToken cancellationToken = default) where TEntity : class
        {
            IQueryable<TEntity> data = _db.Set<TEntity>().AsNoTracking();

            return predicate != null
                ? await data.CountAsync(predicate, cancellationToken)
                : await data.CountAsync(cancellationToken);
        }

        /// <summary>
        /// Retrieves the underlying provider for the repository.
        /// </summary>
        /// <returns>An object representing the repository's data provider.</returns>
        public object GetProvider()
        {
            return _db.GetInfrastructure();
        }
    }


}
