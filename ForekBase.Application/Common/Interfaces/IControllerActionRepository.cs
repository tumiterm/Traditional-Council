#region Usings
using ForekBase.Domain.Entities.Permissions;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces
{
    /// <summary>
    /// Repository contract for managing <see cref="ControllerAction"/> entities (discrete secured endpoints).
    /// </summary>
    public interface IControllerActionRepository : IRepository<ControllerAction>
    {
        /// <summary>
        /// Updates an existing <see cref="ControllerAction"/>.
        /// </summary>
        /// <param name="controllerAction">The populated controller-action entity containing updated values.</param>
        /// <returns>The updated <see cref="ControllerAction"/>.</returns>
        Task<ControllerAction> Update(ControllerAction controllerAction);
    }
}