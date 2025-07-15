
#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities.Common;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Base
{
    public class BaseService<TEntity, TViewModel> : IBaseService<TViewModel>where TEntity : class, IIdentifiable where TViewModel : class, IIdentifiable
    {
        #region Fields
        protected readonly IUnitOfWork _context;
        protected readonly ILogger _logger;
        protected readonly IMapper _mapper;
        private readonly Func<IRepository<TEntity>> _repositoryFunc;
        #endregion
        public BaseService(IUnitOfWork context,ILogger logger,IMapper mapper,Func<IRepository<TEntity>> repositoryFunc)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper;
            _repositoryFunc = repositoryFunc;
        }
        public virtual async Task<ValidationResponse> AddAsync(TViewModel viewModel)
        {
            if (viewModel == null)
            {
                string errorMessage = "Input data is null";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                var entity = _mapper.Map<TEntity>(viewModel);
                entity.Id = Guid.NewGuid(); // optional

                var repository = _repositoryFunc();
                var created = await repository.CreateEntityAsync(entity);
                if (created == null)
                {
                    string errorMessage = $"Failed to create entity of type {typeof(TEntity).Name}";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

                await _context.SaveChangesAsync();
                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding entity");
                return new ValidationResponse("An error occurred while adding the entity.");
            }
        }
        public virtual async Task<ValidationResponse> DeleteAsync(Guid id)
        {
            var repository = _repositoryFunc();

            var entity = await repository.GetEntityAsync<TViewModel>(x => x.Id == id);
            if (entity == null)
            {
                return new ValidationResponse("Entity not found.");
            }

            //await repository.DeleteEntityAsync(entity);
            await _context.SaveChangesAsync();

            return new ValidationResponse();
        }
        public virtual async Task<ValidationResponse> UpdateAsync(TViewModel viewModel)
        {
            var repository = _repositoryFunc();

            var existingEntity = await repository.GetEntityAsync<TEntity>(x => x.Id == viewModel.Id);
            if (existingEntity == null)
                return new ValidationResponse("Entity not found.");

            _mapper.Map(viewModel, existingEntity); 

            await repository.UpdateEntityAsync(existingEntity);
            await _context.SaveChangesAsync();

            return new ValidationResponse();
        }
        public virtual async Task<TViewModel> GetByIdAsync(Guid id, string includes)
        {
            var repository = _repositoryFunc();
            var entity = await repository.GetEntityAsync<TEntity>(e => e.Id == id, includes:includes);

            return _mapper.Map<TViewModel>(entity);
        }

        public async Task<IEnumerable<TEntity>> GetAllAsync<TEntity>(string includes)
        {
            var repository = _repositoryFunc();

            var entities = await repository.GetAllAsync<TViewModel>(includes: includes);
            return _mapper.Map<IEnumerable<TEntity>>(entities);
        }

        public async Task<TEntity> GetEntityAsync<TEntity>(Expression<Func<TEntity, bool>> predicate, string includes = null)
        {
            throw new NotImplementedException();
        }
    }
}
