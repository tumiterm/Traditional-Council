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

namespace ForekBase.Application.Common.Interfaces
{
    public interface IRepository<T> where T : class
    {
        //IEnumerable<T> GetAll(Expression<Func<T, bool>>? filter = null, string? includeProperties = null);
        //T Get(Expression<Func<T, bool>> filter, string? includeProperties = null);
        //void Add(T survey);
        //void Remove(T survey);

        Task<TEntity> GetEntityAsync<TEntity>(Expression<Func<TEntity, bool>> filter, Expression<Func<TEntity, TEntity>> selector = null, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort = null, string includes = null, bool? asNoTracking = null, bool isDirtyRead = false, CancellationToken cancellationToken = default(CancellationToken)) where TEntity : class, IEntity;
        Task<TResult> GetEntityAsync<TEntity, TResult>(Expression<Func<TEntity, bool>> filter, Expression<Func<TEntity, TResult>> selector, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort = null, string includes = null, bool? asNoTracking = null, bool isDirtyRead = false, CancellationToken cancellationToken = default(CancellationToken)) where TEntity : class, IEntity;
        Task<ICollection<TEntity>> GetEntitiesAsync<TEntity>(Expression<Func<TEntity, TEntity>> selector = null, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort = null, string includes = null, bool? asNoTracking = null, bool isDirtyRead = false, int take = 0, int skip = 0, CancellationToken cancellationToken = default(CancellationToken)) where TEntity : class, IEntity;
        Task<ICollection<TEntity>> GetEntitiesAsync<TEntity>(Expression<Func<TEntity, bool>> filter, Expression<Func<TEntity, TEntity>> selector = null, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort = null, string includes = null, bool? asNoTracking = null, bool isDirtyRead = false, int take = 0, int skip = 0, CancellationToken cancellationToken = default(CancellationToken)) where TEntity : class, IEntity;
        Task<ICollection<TResult>> GetEntitiesAsync<TEntity, TResult>(Expression<Func<TEntity, bool>> filter, Expression<Func<TEntity, TResult>> selector, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort = null, string includes = null, bool? asNoTracking = null, bool isDirtyRead = false, int take = 0, int skip = 0, CancellationToken cancellationToken = default(CancellationToken)) where TEntity : class, IEntity;
        IAsyncEnumerator<ICollection<TEntity>> GetEntitiesBatchedAsync<TEntity>(int batchSize, Expression<Func<TEntity, TEntity>> selector = null, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort = null, string includes = null, bool? asNoTracking = null, bool isDirtyRead = false, CancellationToken cancellationToken = default(CancellationToken)) where TEntity : class, IEntity;
        IAsyncEnumerator<ICollection<TEntity>> GetEntitiesBatchedAsync<TEntity>(int batchSize, Expression<Func<TEntity, bool>> filter, Expression<Func<TEntity, TEntity>> selector = null, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort = null, string includes = null, bool? asNoTracking = null, bool isDirtyRead = false, CancellationToken cancellationToken = default(CancellationToken)) where TEntity : class, IEntity;
        IAsyncEnumerator<ICollection<TResult>> GetEntitiesBatchedAsync<TEntity, TResult>(int batchSize, Expression<Func<TEntity, TResult>> selector, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort = null, string includes = null, bool? asNoTracking = null, bool isDirtyRead = false, CancellationToken cancellationToken = default(CancellationToken)) where TEntity : class, IEntity;
        IAsyncEnumerator<ICollection<TResult>> GetEntitiesBatchedAsync<TEntity, TResult>(int batchSize, Expression<Func<TEntity, bool>> filter, Expression<Func<TEntity, TResult>> selector, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort = null, string includes = null, bool? asNoTracking = null, bool isDirtyRead = false, CancellationToken cancellationToken = default(CancellationToken)) where TEntity : class, IEntity;
        Task DeleteEntityAsync(object entity, CancellationToken cancellationToken = default(CancellationToken));
        Task DeleteEntityAsync(object entity, bool performExistenceCheck, object[] keyValues = null, CancellationToken cancellationToken = default(CancellationToken));
        Task SaveChangesAsync(CancellationToken cancellationToken = default(CancellationToken));
        Task<ValidationResponse> SaveChangesAsync(bool performValidation, CancellationToken cancellationToken = default(CancellationToken));
        Task<TEntity> CreateEntityAsync<TEntity>(TEntity entity, bool isOrUpdate = false, object[] keyValues = null, CancellationToken cancellationToken = default(CancellationToken)) where TEntity : class, IEntity;
        Task<TEntity> CreateEntityAsync<TEntity>(TEntity entity, Func<TEntity, Expression<Func<TEntity, bool>>> wherefilter, object[] keyValues = null, CancellationToken cancellationToken = default(CancellationToken)) where TEntity : class, IEntity;
        Task<TEntity> UpdateEntityAsync<TEntity>(TEntity entity, bool isOrCreate = false, bool performDisconnectedChecks = true, bool performDeletes = true, object[] keyValues = null, CancellationToken cancellationToken = default(CancellationToken)) where TEntity : class, IEntity;
        Task<TEntity> UpdateEntityAsync<TEntity>(TEntity entity, Func<TEntity, Expression<Func<TEntity, bool>>> wherefilter, bool isOrCreate = false, bool performDeletes = true, object[] keyValues = null, CancellationToken cancellationToken = default(CancellationToken)) where TEntity : class, IEntity;
        Task<int> ExecuteCommandAsync(string command, CancellationToken cancellationToken = default(CancellationToken));
        int ExecuteCommand(string command);
        Task<ICollection<TEntity>> ExecuteQueryAsync<TEntity>(string query, bool? asNoTracking = null, bool isDirtyRead = false, CancellationToken cancellationToken = default(CancellationToken)) where TEntity : class, new();
        Task<ICollection<TEntity>> ExecuteValueTypeQueryAsync<TEntity>(string query, bool? asNoTracking = null, bool isDirtyRead = false, CancellationToken cancellationToken = default(CancellationToken)) where TEntity : struct;
        ICollection<TEntity> ExecuteQuery<TEntity>(string query, bool? asNoTracking = null, bool isDirtyRead = false) where TEntity : class, new();
        Task<ValidationResponse> SaveEntityAsync<TEntity>(TEntity entity, CancellationToken cancellationToken = default(CancellationToken)) where TEntity : class, IEntity;
        Task<ValidationResponse> SaveEntityAsync<TEntity>(TEntity entity, ValidationResponse validationResponse, CancellationToken cancellationToken = default(CancellationToken)) where TEntity : class, IEntity;
        Task<TEntity> GetEntityByCodeAsync<TEntity>(string code, string includes = "", CancellationToken cancellationToken = default(CancellationToken)) where TEntity : class, IEntity, new();
        Task<TEntity> GetEntityByIdAsync<TEntity>(Guid id, string includes = "", CancellationToken cancellationToken = default(CancellationToken)) where TEntity : class, IEntity, new();
        object GetProvider();
    }
}
