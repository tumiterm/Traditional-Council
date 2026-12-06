// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CouncilScope helper

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities.Common;
using System;
#endregion

namespace ForekBase.Application.Common.Utility
{
    /// <summary>
    /// Turns a write aimed at another council into a message a user can act on.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is not the thing that stops the write. <c>ApplicationDbContext.RefuseCouncilEscape</c>
    /// does that, centrally, for every entity and every module, and it cannot be bypassed by
    /// forgetting to call anything. What it cannot do is explain itself: it throws, and a
    /// service's generic catch reports "an unexpected error occurred", which is both unhelpful
    /// and untrue — a refusal is the most expected thing in the world.
    /// </para>
    /// <para>
    /// So this is checked first on the write paths a form post can carry a council into, and
    /// the save-time refusal stays behind it as the guarantee. Belt and braces, with the
    /// braces being the part that holds.
    /// </para>
    /// </remarks>
    public static class CouncilScope
    {
        /// <summary>
        /// Returns a validation failure when a confined user is writing to another council,
        /// and <see langword="null"/> when the write is theirs to make.
        /// </summary>
        /// <param name="councilContext">The council the user is confined to, if any.</param>
        /// <param name="requested">The council the request named.</param>
        /// <param name="what">What was being recorded, for the message. For example "a member".</param>
        /// <returns>The failure to return to the caller, or <see langword="null"/> to proceed.</returns>
        public static ValidationResponse Refuse(
            ICouncilContext councilContext, Guid requested, string what)
        {
            if (councilContext == null || !councilContext.IsCouncilScoped)
            {
                return null;
            }

            return councilContext.CurrentCouncilId == requested
                ? null
                : new ValidationResponse(
                    $"You can only record {what} for your own traditional council.");
        }
    }
}
