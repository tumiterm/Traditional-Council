// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the AssignUserCouncilViewModel class

#region Usings
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// The council an account is confined to, and the councils it could be confined to.
    /// </summary>
    /// <remarks>
    /// Phase H. Separate from <see cref="AssignUserRolesViewModel"/> rather than bolted onto
    /// it, because the two answer different questions about an account — what it may do, and
    /// whose records it may do it to — and they are saved by different forms. They share a
    /// screen, not a model.
    /// </remarks>
    public class AssignUserCouncilViewModel
    {
        /// <summary>Gets or sets the account being confined.</summary>
        [Required]
        public Guid UserId { get; set; }

        /// <summary>Gets or sets the account's display name, for the heading.</summary>
        public string UserDisplayName { get; set; }

        /// <summary>
        /// Gets or sets the council the account is confined to, or <see langword="null"/> when
        /// it is not confined to one.
        /// </summary>
        [Display(Name = "Traditional Council")]
        public Guid? TraditionalCouncilId { get; set; }

        /// <summary>
        /// Gets or sets the name of the council the account is currently confined to, or
        /// <see langword="null"/>.
        /// </summary>
        public string CurrentCouncilName { get; set; }

        /// <summary>Gets or sets the councils this administrator may confine the account to.</summary>
        public IList<CouncilChoice> Councils { get; set; } = new List<CouncilChoice>();

        /// <summary>
        /// Gets or sets a value indicating whether the account being changed is the signed-in
        /// user's own.
        /// </summary>
        /// <remarks>
        /// Worth saying on the screen, because confining your own account takes effect on your
        /// very next request and an administrator who does it by accident has just restricted
        /// themselves — and, if they were the only unconfined account, restricted the last
        /// person who could undo it.
        /// </remarks>
        public bool IsOwnAccount { get; set; }

        /// <summary>One council on offer.</summary>
        public sealed class CouncilChoice
        {
            /// <summary>Gets or sets the council's identifier.</summary>
            public Guid Id { get; set; }

            /// <summary>Gets or sets the council's name.</summary>
            public string Name { get; set; }
        }
    }
}
