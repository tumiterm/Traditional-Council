using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;

namespace ForekBase.Infrastructure.Repository
{
    public class Repository<T> : IRepository<T> where T : class
    {

        private readonly ApplicationDbContext _db;

        internal DbSet<T> dbSet;

        public Repository(ApplicationDbContext db)
        {
            _db = db;
            dbSet = _db.Set<T>();
        }

        public Task DeleteEntityAsync(object entity, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public Task DeleteEntityAsync(object entity, bool performExistenceCheck, object[] keyValues = null, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public int ExecuteCommand(string command)
        {
            throw new NotImplementedException();
        }

        public Task<int> ExecuteCommandAsync(string command, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public ICollection<TEntity> ExecuteQuery<TEntity>(string query, bool? asNoTracking = null, bool isDirtyRead = false) where TEntity : class, new()
        {
            throw new NotImplementedException();
        }

        public Task<ICollection<TEntity>> ExecuteQueryAsync<TEntity>(string query, bool? asNoTracking = null, bool isDirtyRead = false, CancellationToken cancellationToken = default) where TEntity : class, new()
        {
            throw new NotImplementedException();
        }

        public Task<ICollection<TEntity>> ExecuteValueTypeQueryAsync<TEntity>(string query, bool? asNoTracking = null, bool isDirtyRead = false, CancellationToken cancellationToken = default) where TEntity : struct
        {
            throw new NotImplementedException();
        }

        public object GetProvider()
        {
            throw new NotImplementedException();
        }

        public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                await _db.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error saving changes: {ex.Message}");
            }
        }

        public Task<ValidationResponse> SaveChangesAsync(bool performValidation, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        async Task<TEntity> IRepository<T>.CreateEntityAsync<TEntity>(TEntity entity, bool isOrUpdate, object[] keyValues, CancellationToken cancellationToken)
        {
            var entityDbSet = _db.Set<TEntity>();

            if (isOrUpdate && keyValues != null && keyValues.Length > 0)
            {
                var existingEntity = await entityDbSet.FindAsync(keyValues, cancellationToken);

                if (existingEntity != null)
                {
                    _db.Entry(existingEntity).CurrentValues.SetValues(entity);
                }
                else
                {
                    entityDbSet.Add(entity);
                }
            }
            else
            {
                entityDbSet.Add(entity);
            }

            try
            {
                await _db.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error creating/updating entity: {ex.Message}");
            }

            return entity;
        }

        async Task<TEntity> IRepository<T>.CreateEntityAsync<TEntity>(TEntity entity, Func<TEntity, Expression<Func<TEntity, bool>>> wherefilter, object[] keyValues, CancellationToken cancellationToken)
        {
            var entityDbSet = _db.Set<TEntity>();

            var filterExpression = wherefilter(entity);

            var existingEntity = await entityDbSet.FirstOrDefaultAsync(filterExpression, cancellationToken);

            if (existingEntity != null)
            {
                _db.Entry(existingEntity).CurrentValues.SetValues(entity);
            }
            else
            {
                entityDbSet.Add(entity);
            }

            try
            {
                await _db.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error creating/updating entity: {ex.Message}");
            }

            return entity;
        }

        async Task<ICollection<TEntity>> IRepository<T>.GetEntitiesAsync<TEntity>(Expression<Func<TEntity, TEntity>> selector, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort, string includes, bool? asNoTracking, bool isDirtyRead, int take, int skip, CancellationToken cancellationToken)
        {
            IQueryable<TEntity> query = _db.Set<TEntity>();

            if (!string.IsNullOrWhiteSpace(includes))
            {
                foreach (var includeProperty in includes.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    query = query.Include(includeProperty);
                }
            }

            if (asNoTracking.HasValue && asNoTracking.Value)
            {
                query = query.AsNoTracking();
            }

            if (sort != null)
            {
                query = sort(query);
            }

            if (skip > 0)
            {
                query = query.Skip(skip);
            }
            if (take > 0)
            {
                query = query.Take(take);
            }

            if (selector != null)
            {
                return await query.Select(selector).ToListAsync(cancellationToken);
            }

            return await query.ToListAsync(cancellationToken);
        }

        async Task<ICollection<TEntity>> IRepository<T>.GetEntitiesAsync<TEntity>(Expression<Func<TEntity, bool>> filter, Expression<Func<TEntity, TEntity>> selector, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort, string includes, bool? asNoTracking, bool isDirtyRead, int take, int skip, CancellationToken cancellationToken)
        {
            IQueryable<TEntity> query = _db.Set<TEntity>();

            // Apply filtering
            if (filter != null)
            {
                query = query.Where(filter);
            }

            // Handle includes
            if (!string.IsNullOrWhiteSpace(includes))
            {
                foreach (var includeProperty in includes.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    query = query.Include(includeProperty);
                }
            }

            // Apply AsNoTracking if necessary
            if (asNoTracking.HasValue && asNoTracking.Value)
            {
                query = query.AsNoTracking();
            }

            // Apply sorting
            if (sort != null)
            {
                query = sort(query);
            }

            // Handle paging
            if (skip > 0)
            {
                query = query.Skip(skip);
            }
            if (take > 0)
            {
                query = query.Take(take);
            }

            // Apply selector if available
            if (selector != null)
            {
                return await query.Select(selector).ToListAsync(cancellationToken);
            }

            return await query.ToListAsync(cancellationToken);
        }

        async Task<ICollection<TResult>> IRepository<T>.GetEntitiesAsync<TEntity, TResult>(Expression<Func<TEntity, bool>> filter, Expression<Func<TEntity, TResult>> selector, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort, string includes, bool? asNoTracking, bool isDirtyRead, int take, int skip, CancellationToken cancellationToken)
        {
            IQueryable<TEntity> query = _db.Set<TEntity>();

            if (!string.IsNullOrWhiteSpace(includes))
            {
                foreach (var includeProperty in includes.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    query = query.Include(includeProperty);
                }
            }

            if (asNoTracking.HasValue && asNoTracking.Value)
            {
                query = query.AsNoTracking();
            }

            if (sort != null)
            {
                query = sort(query);
            }

            // Handle paging
            if (skip > 0)
            {
                query = query.Skip(skip);
            }
            if (take > 0)
            {
                query = query.Take(take);
            }

            // Apply selector
            return await query.Select(selector).ToListAsync(cancellationToken);
        }

        IAsyncEnumerator<ICollection<TEntity>> IRepository<T>.GetEntitiesBatchedAsync<TEntity>(int batchSize, Expression<Func<TEntity, TEntity>> selector, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort, string includes, bool? asNoTracking, bool isDirtyRead, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        IAsyncEnumerator<ICollection<TEntity>> IRepository<T>.GetEntitiesBatchedAsync<TEntity>(int batchSize, Expression<Func<TEntity, bool>> filter, Expression<Func<TEntity, TEntity>> selector, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort, string includes, bool? asNoTracking, bool isDirtyRead, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        IAsyncEnumerator<ICollection<TResult>> IRepository<T>.GetEntitiesBatchedAsync<TEntity, TResult>(int batchSize, Expression<Func<TEntity, TResult>> selector, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort, string includes, bool? asNoTracking, bool isDirtyRead, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        IAsyncEnumerator<ICollection<TResult>> IRepository<T>.GetEntitiesBatchedAsync<TEntity, TResult>(int batchSize, Expression<Func<TEntity, bool>> filter, Expression<Func<TEntity, TResult>> selector, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort, string includes, bool? asNoTracking, bool isDirtyRead, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        async Task<TEntity> IRepository<T>.GetEntityAsync<TEntity>(Expression<Func<TEntity, bool>> filter, Expression<Func<TEntity, TEntity>> selector, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort, string includes, bool? asNoTracking, bool isDirtyRead, CancellationToken cancellationToken)
        {
            IQueryable<TEntity> query = _db.Set<TEntity>();

            if (filter != null)
            {
                query = query.Where(filter);
            }

            if (!string.IsNullOrWhiteSpace(includes))
            {
                foreach (var includeProperty in includes.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    query = query.Include(includeProperty);
                }
            }

            if (asNoTracking.HasValue && asNoTracking.Value)
            {
                query = query.AsNoTracking();
            }

            if (isDirtyRead)
            {
                // In a real-world case, you'd use specific transaction isolation level here.
                // We can leave it out unless there's a real need for this.
            }

            if (sort != null)
            {
                query = sort(query);
            }

            if (selector != null)
            {
                return await query.Select(selector).FirstOrDefaultAsync(cancellationToken);
            }

            return await query.FirstOrDefaultAsync(cancellationToken);
        }
    

        async Task<TResult> IRepository<T>.GetEntityAsync<TEntity, TResult>(Expression<Func<TEntity, bool>> filter, Expression<Func<TEntity, TResult>> selector, Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>> sort, string includes, bool? asNoTracking, bool isDirtyRead, CancellationToken cancellationToken)
        {
            IQueryable<TEntity> query = _db.Set<TEntity>();

            if (filter != null)
            {
                query = query.Where(filter);
            }

            if (!string.IsNullOrWhiteSpace(includes))
            {
                foreach (var includeProperty in includes.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    query = query.Include(includeProperty);
                }
            }

            if (asNoTracking.HasValue && asNoTracking.Value)
            {
                query = query.AsNoTracking();
            }

            if (sort != null)
            {
                query = sort(query);
            }

            return await query.Select(selector).FirstOrDefaultAsync(cancellationToken);
        }

        //good
        async Task<TEntity> IRepository<T>.GetEntityByCodeAsync<TEntity>(string code, string includes, CancellationToken cancellationToken)
        {
            IQueryable<TEntity> query = _db.Set<TEntity>();

            if (!string.IsNullOrWhiteSpace(includes))
            {
                foreach (var includeProperty in includes.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    query = query.Include(includeProperty);
                }
            }

            return await query.FirstOrDefaultAsync(e => EF.Property<string>(e, "Code") == code, cancellationToken);
        }

        //good
        async Task<TEntity> IRepository<T>.GetEntityByIdAsync<TEntity>(Guid id, string includes, CancellationToken cancellationToken)
        {
            IQueryable<TEntity> query = _db.Set<TEntity>();

            if (!string.IsNullOrWhiteSpace(includes))
            {
                foreach (var includeProperty in includes.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    query = query.Include(includeProperty);
                }
            }

            return await query.FirstOrDefaultAsync(e => EF.Property<Guid>(e, "Id") == id, cancellationToken);
        }

        //good
        async Task<ValidationResponse> IRepository<T>.SaveEntityAsync<TEntity>(TEntity entity, CancellationToken cancellationToken)
        {
            var entityDbSet = _db.Set<TEntity>();

            if (_db.Entry(entity).State == EntityState.Detached)
            {
                entityDbSet.Add(entity); 
            }
            else
            {
                _db.Entry(entity).State = EntityState.Modified;
            }

            try
            {
                await _db.SaveChangesAsync(cancellationToken);

                return new ValidationResponse
                {
                    IsSuccess = true,
                    IsError = false,
                    ReturnCode = "200"
                };
            }
            catch (Exception ex)
            {
                return new ValidationResponse
                {
                    IsSuccess = false,
                    IsError = true,
                    ErrorDescription = ex.Message
                };
            }
        }

        //good
       async Task<ValidationResponse> IRepository<T>.SaveEntityAsync<TEntity>(TEntity entity, ValidationResponse validationResponse, CancellationToken cancellationToken)
        {
            var entityDbSet = _db.Set<TEntity>();

            if (_db.Entry(entity).State == EntityState.Detached)
            {
                entityDbSet.Add(entity);
            }
            else
            {
                _db.Entry(entity).State = EntityState.Modified;
            }

            try
            {
                await _db.SaveChangesAsync(cancellationToken);

                validationResponse.IsSuccess = true;

                validationResponse.IsError = false;

                validationResponse.ReturnCode = "200";
            }
            catch (Exception ex)
            {
                // Handle the exception and update the validation response
                validationResponse.IsSuccess = false;
                validationResponse.IsError = true;
                validationResponse.ErrorDescription = ex.Message;
            }

            return validationResponse;
        }

        //good
        async Task<TEntity> IRepository<T>.UpdateEntityAsync<TEntity>(TEntity entity, bool isOrCreate, bool performDisconnectedChecks, bool performDeletes, object[] keyValues, CancellationToken cancellationToken)
        {
            var entityDbSet = _db.Set<TEntity>();

            if (performDisconnectedChecks && _db.Entry(entity).State == EntityState.Detached)
            {
                var existingEntity = await entityDbSet.FindAsync(keyValues);

                if (existingEntity != null)
                {
                    _db.Entry(existingEntity).CurrentValues.SetValues(entity);
                }
                else if (isOrCreate)
                {
                    entityDbSet.Add(entity);
                }
                else
                {
                    return null;
                }
            }
            else
            {
                _db.Entry(entity).State = EntityState.Modified;
            }

            try
            {
                await _db.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error updating entity: {ex.Message}");
            }

            return entity;
        }
        //good
        async Task<TEntity> IRepository<T>.UpdateEntityAsync<TEntity>(TEntity entity, Func<TEntity, Expression<Func<TEntity, bool>>> wherefilter, bool isOrCreate, bool performDeletes, object[] keyValues, CancellationToken cancellationToken)
        {
            var entityDbSet = _db.Set<TEntity>();

            var filterExpression = wherefilter(entity);

            var existingEntity = await entityDbSet.FirstOrDefaultAsync(filterExpression, cancellationToken);

            if (existingEntity != null)
            {
                _db.Entry(existingEntity).CurrentValues.SetValues(entity);
            }
            else if (isOrCreate)
            {
                entityDbSet.Add(entity);
            }
            else
            {
                return null;
            }

            try
            {
                await _db.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error updating entity: {ex.Message}");
            }

            return entity;
        }
    }
}
