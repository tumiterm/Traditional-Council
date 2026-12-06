// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the HeadsmanChange Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// One recorded change to a headman's standing, or to a jurisdiction they held.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The headman record holds today's facts; this holds how they got there. Until now the
    /// module had neither: <c>Headsman</c> carried <see cref="eAppointmentStatus"/> and
    /// <c>IsActive</c> with nothing linking them, no path to change a standing, and no
    /// history at all - so a headman could be recorded as retired and go on serving, and
    /// nothing anywhere said when or why a tenure ended.
    /// </para>
    /// <para>
    /// Nothing updates or deletes a row here. The service only ever appends, in the same
    /// save as the change it describes, so a standing can never move without the reason
    /// for it being recorded alongside.
    /// </para>
    /// </remarks>
    [Table("HeadsmanChange", Schema = "MasterData")]
    [Index(nameof(HeadsmanId), nameof(EffectiveOn))]
    public class HeadsmanChange : IEntity
    {
        /// <summary>Gets or sets the unique identifier for the change.</summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>Gets or sets the headman the change belongs to.</summary>
        public Guid HeadsmanId { get; set; }

        /// <summary>Gets or sets the headman the change belongs to.</summary>
        public Headsman Headsman { get; set; }

        /// <summary>Gets or sets what kind of change this is.</summary>
        public eHeadsmanChangeType ChangeType { get; set; }

        /// <summary>
        /// Gets or sets the value before the change, as it was shown to the user.
        /// </summary>
        /// <remarks>Null for an appointment, which has nothing before it.</remarks>
        [MaxLength(150)]
        public string? PreviousValue { get; set; }

        /// <summary>Gets or sets the value after the change, as it is shown to the user.</summary>
        [MaxLength(150)]
        public string? NewValue { get; set; }

        /// <summary>Gets or sets why the change was made.</summary>
        /// <remarks>
        /// Required whenever a tenure ends. A standing that ends someone's office without a
        /// recorded reason is the gap this table exists to close.
        /// </remarks>
        [MaxLength(512)]
        public string? Reason { get; set; }

        /// <summary>Gets or sets the authority under which the change was made.</summary>
        /// <remarks>
        /// A headman is appointed by, and answers to, a senior traditional leader, so a
        /// suspension or removal is somebody's decision and the register should say whose.
        /// </remarks>
        [MaxLength(256)]
        public string? Authority { get; set; }

        /// <summary>Gets or sets the date the change took effect.</summary>
        public DateTime EffectiveOn { get; set; }

        /// <inheritdoc/>
        [MaxLength(200)]
        public string Name { get; set; }

        /// <inheritdoc/>
        public string CreatedBy { get; set; } = "System";

        /// <inheritdoc/>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <inheritdoc/>
        public string ModifiedBy { get; set; } = "System";

        /// <inheritdoc/>
        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <inheritdoc/>
        public bool IsActive { get; set; } = true;

        /// <inheritdoc/>
        public string Version { get; set; } = "1.0.0";
    }
}
