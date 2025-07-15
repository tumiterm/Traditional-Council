using ForekBase.Domain.Entities.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Application.Service.Base
{
    public interface IBaseService<TViewModel>
    {
        Task<ValidationResponse> AddAsync(TViewModel viewModel);
        Task<ValidationResponse> UpdateAsync(TViewModel viewModel);
        Task<ValidationResponse> DeleteAsync(Guid id);
        Task<TViewModel> GetByIdAsync(Guid id, string includes = null);
        Task<TEntity> GetEntityAsync<TEntity>(Expression<Func<TEntity, bool>> predicate, string includes = null);
        Task<IEnumerable<TEntity>> GetAllAsync<TEntity>(string includes = null);
    }
}
