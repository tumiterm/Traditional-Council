// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    01/01/2025 15:39 PM
// Purpose:         Defines the IRepository Interface


#region Usings
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces
{
    /// <summary>
    /// Represents a generic repository interface for performing CRUD operations and other queries.
    /// </summary>
    /// <typeparam name="T">The type of entity the repository manages.</typeparam>
    public interface IRepository<T> where T : class
    {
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
        Task<TEntity> GetEntityAsync<TEntity>(Expression<Func<TEntity, bool>> filter, Expression<Func<TEntity, TEntity>> selector = null, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort = null, string includes = null, bool? asNoTracking = null, bool isDirtyRead = false, CancellationToken cancellationToken = default(CancellationToken)) where TEntity : class;

        Task<ICollection<TEntity>> GetAllAsync<TEntity>(Expression<Func<TEntity, bool>> filter = null, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort = null, string includes = null, bool? asNoTracking = null, bool isDirtyRead = false, CancellationToken cancellationToken = default) where TEntity : class;

        /// <summary>
        /// Asynchronously retrieves a collection of projected results based on the specified criteria.
        /// </summary>
        /// <typeparam name="TEntity">The type of the entity being queried.</typeparam>
        /// <typeparam name="TSelect">
        /// The type of the result projection (e.g., a specific property, an anonymous type, or a DTO).
        /// </typeparam>
        /// <param name="filter">
        /// An optional expression to filter the entities (e.g., <c>x => x.IsActive</c>).
        /// </param>
        /// <param name="selector">
        /// An expression that defines the shape of the result (e.g., <c>x => x.Name</c> or <c>x => new { x.Name, x.Email }</c>).
        /// </param>
        /// <param name="sort">
        /// An optional function to apply sorting to the query (e.g., <c>q => q.OrderBy(x => x.CreatedDate)</c>).
        /// </param>
        /// <param name="includes">
        /// A comma-separated list of related entities to include in the query (e.g., <c>"Orders,Profile"</c>).
        /// </param>
        /// <param name="asNoTracking">
        /// If <c>true</c>, disables change tracking for performance optimization. Default is <c>null</c>.
        /// </param>
        /// <param name="isDirtyRead">
        /// If <c>true</c>, allows reading uncommitted data (read uncommitted isolation level). Default is <c>false</c>.
        /// </param>
        /// <param name="cancellationToken">
        /// A token to cancel the asynchronous operation.
        /// </param>
        /// <returns>
        /// A task representing the asynchronous operation, containing a collection of projected results of type <typeparamref name="TSelect"/>.
        /// </returns>
        Task<ICollection<TSelect>> GetAllByAsync<TEntity, TSelect>(Expression<Func<TEntity, bool>> filter = null,Expression<Func<TEntity, TSelect>> selector = null,Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort = null,string includes = null,bool? asNoTracking = null,bool isDirtyRead = false, CancellationToken cancellationToken = default) where TEntity : class;

        /// <summary>
        /// Deletes an entity, either by soft delete or hard delete.
        /// </summary>
        /// <param name="entity">The entity to delete.</param>
        /// <param name="performExistenceCheck">Optional. Indicates whether to verify the existence of the entity before deleting.</param>
        /// <param name="keyValues">Optional. Primary key values for locating the entity if existence check is enabled.</param>
        /// <param name="cancellationToken">Optional. A token to observe while waiting for the task to complete.</param>
        /// <returns>A task representing the asynchronous delete operation.</returns>
        Task DeleteEntityAsync(T entity, bool performExistenceCheck = true, object[] keyValues = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Creates a new entity and saves it to the data source.
        /// </summary>
        /// <typeparam name="TEntity">The type of the entity to create.</typeparam>
        /// <param name="entity">The entity to create.</param>
        /// <param name="wherefilter">Optional. A filter to check if the entity already exists.</param>
        /// <param name="keyValues">Optional. Primary key values for locating the entity if existence check is required.</param>
        /// <param name="cancellationToken">Optional. A token to observe while waiting for the task to complete.</param>
        /// <returns>A task representing the asynchronous operation, returning the created entity.</returns>
        Task<TEntity> CreateEntityAsync<TEntity>(TEntity entity, Func<TEntity, Expression<Func<TEntity, bool>>> whereFilter = null, CancellationToken cancellationToken = default) where TEntity : class;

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
        Task<TEntity> UpdateEntityAsync<TEntity>(TEntity entity, Func<TEntity, Expression<Func<TEntity, bool>>> whereFilter = null, bool isOrCreate = false, CancellationToken cancellationToken = default) where TEntity : class;

        /// <summary>
        /// Executes a raw SQL command asynchronously.
        /// </summary>
        /// <param name="command">The SQL command to execute.</param>
        /// <param name="cancellationToken">Optional. A token to observe while waiting for the task to complete.</param>
        /// <returns>A task representing the asynchronous operation, returning the number of affected rows.</returns>
        Task<int> ExecuteCommandAsync(string command, CancellationToken cancellationToken = default(CancellationToken));


        /// <summary>
        /// Executes a raw SQL command synchronously.
        /// </summary>
        /// <param name="command">The SQL command to execute.</param>
        /// <returns>The number of affected rows.</returns>
        int ExecuteCommand(string command);


        /// <summary>
        /// Executes a raw SQL query asynchronously and retrieves a collection of entities.
        /// </summary>
        /// <typeparam name="TEntity">The type of the entities to retrieve.</typeparam>
        /// <param name="query">The SQL query to execute.</param>
        /// <param name="asNoTracking">Optional. Specifies whether the query should be no-tracking (default: true).</param>
        /// <param name="isDirtyRead">Optional. Indicates if a dirty read (e.g., WITH (NOLOCK)) should be performed (default: false).</param>
        /// <param name="cancellationToken">Optional. A token to observe while waiting for the task to complete.</param>
        /// <returns>A task representing the asynchronous operation, returning a collection of entities.</returns>
        Task<ICollection<TEntity>> ExecuteQueryAsync<TEntity>(string query, object[] parameters, bool? asNoTracking = null, bool isDirtyRead = false, CancellationToken cancellationToken = default) where TEntity : class;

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
        Task<bool> DoesEntityExistAsync<TEntity>(Expression<Func<TEntity, bool>> predicate = null, CancellationToken cancellationToken = default) where TEntity : class;

        /// <summary>
        /// Counts the entities matching the specified predicate.
        /// </summary>
        /// <typeparam name="TEntity">The type of the entity to count.</typeparam>
        /// <param name="predicate">
        /// Optional. A filter expression. If null, every entity of the type is counted.
        /// </param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>
        /// A task representing the asynchronous operation, returning the number of matches.
        /// </returns>
        /// <remarks>
        /// Added for the burial screens, which need the number of plots in a cemetery to decide
        /// whether it is full. Without this the only way to count was to materialise every row
        /// through GetAllAsync and count the list in memory.
        /// </remarks>
        Task<int> CountAsync<TEntity>(Expression<Func<TEntity, bool>> predicate = null, CancellationToken cancellationToken = default) where TEntity : class;


        /// <summary>
        /// Retrieves the underlying provider for the repository.
        /// </summary>
        /// <returns>An object representing the repository's data provider.</returns>
        object GetProvider();
    }
}
