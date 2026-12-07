using ForekBase.Domain.DTOs;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Permissions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Application.Service.Permissions
{
    public interface IUserRoleService
    {
        Task<IReadOnlyList<Role>> GetAllActiveRolesAsync();
        Task<IReadOnlyList<Role>> GetUserRolesAsync(Guid userId);
        Task<IReadOnlyList<ControllerActionDto>> GetRolePermissionsFlattenedAsync(IEnumerable<Guid> roleIds);
        Task<ValidationResponse> ReplaceUserRolesAsync(Guid userId, IEnumerable<Guid> newRoleIds, string actor);

        /// <summary>
        /// Gets the grants an account holds on the strength of one council membership.
        /// </summary>
        /// <param name="membershipId">The membership.</param>
        /// <returns>
        /// Every grant tagged with that membership, revoked ones included, newest change
        /// first - the revoked ones are what reinstatement has to put back, so a caller that
        /// only saw the live ones could not show why a suspended member has no access.
        /// </returns>
        Task<IReadOnlyList<UserRole>> GetMembershipGrantsAsync(Guid membershipId);

        /// <summary>
        /// Makes an account's membership-earned grants exactly the roles named.
        /// </summary>
        /// <param name="userId">The account the membership signs in with.</param>
        /// <param name="membershipId">The membership the grants are made on the strength of.</param>
        /// <param name="roleIds">The roles the membership is to carry; empty takes them all away.</param>
        /// <param name="actor">The acting user, for the audit columns.</param>
        /// <returns>Validation response indicating success or failure.</returns>
        /// <remarks>
        /// <para>
        /// Requirements 30 and 32. Deliberately separate from
        /// <see cref="ReplaceUserRolesAsync"/> rather than a flag on it: that method is the
        /// account's own screen and owns the grants with no membership behind them, this one
        /// owns the grants a seat earned. Each leaves the other's grants alone, so setting a
        /// member's roles cannot quietly strip an administrator's, and requirement 52 can take
        /// away what a membership gave without touching anything else.
        /// </para>
        /// <para>
        /// A role already held as an account grant is reported rather than duplicated - the
        /// database would refuse the second live row in any case.
        /// </para>
        /// </remarks>
        Task<ValidationResponse> SetMembershipGrantsAsync(
            Guid userId, Guid membershipId, IEnumerable<Guid> roleIds, string actor);
    }
}
