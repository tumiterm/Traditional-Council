// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CulturalCeremonyTypeViewModel Class

#region Usings
using System;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.Events
{
    /// <summary>
    /// A kind of ceremony, as the ceremonies screen reads and posts it.
    /// </summary>
    /// <remarks>
    /// Read and write, but not symmetrical: <see cref="IsSystem"/>,
    /// <see cref="IsShared"/> and <see cref="EventCount"/> are answers, not fields, and the
    /// service never reads them off a posted form. Whether a ceremony is shared follows from
    /// who is adding it, and whether it may be deleted follows from how many events name it.
    /// </remarks>
    public class CulturalCeremonyTypeViewModel
    {
        /// <summary>Gets or sets the ceremony's identifier. Empty when registering one.</summary>
        public Guid Id { get; set; }

        /// <summary>Gets or sets the ceremony's name, as a council reads it.</summary>
        [Required(ErrorMessage = "A ceremony needs a name.")]
        [MaxLength(150, ErrorMessage = "A ceremony's name cannot be longer than 150 characters.")]
        public string Name { get; set; }

        /// <summary>Gets or sets what the ceremony is, for somebody who does not know.</summary>
        [MaxLength(500, ErrorMessage = "A description cannot be longer than 500 characters.")]
        public string Description { get; set; }

        /// <summary>Gets or sets where the ceremony sorts in the picker.</summary>
        public int DisplayOrder { get; set; }

        /// <summary>
        /// Gets or sets whether the ceremony is offered when registering an event.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Gets or sets whether the ceremony came from the standard list. Read-only.
        /// </summary>
        /// <remarks>
        /// A system ceremony may be renamed, described and reordered - a council knows its own
        /// ceremonies by its own names - but it cannot be deleted, because the national list is
        /// what the seeder and the migration work from.
        /// </remarks>
        public bool IsSystem { get; set; }

        /// <summary>
        /// Gets or sets whether every council in the tenant holds this ceremony. Read-only.
        /// </summary>
        public bool IsShared { get; set; }

        /// <summary>
        /// Gets or sets whether the signed-in user may change this ceremony. Read-only.
        /// </summary>
        /// <remarks>
        /// False for a shared ceremony seen by a clerk confined to one council: they may use
        /// it, but renaming or retiring it would change it for every other council too. The
        /// service refuses those operations in any case; this is so the screen does not draw
        /// buttons that cannot work.
        /// </remarks>
        public bool CanManage { get; set; }

        /// <summary>
        /// Gets or sets how many events name this ceremony. Read-only.
        /// </summary>
        /// <remarks>
        /// On the screen so that "this cannot be deleted" is never a bare refusal: the number
        /// of events holding it is the reason, and retiring it is the thing to do instead.
        /// </remarks>
        public int EventCount { get; set; }
    }
}
