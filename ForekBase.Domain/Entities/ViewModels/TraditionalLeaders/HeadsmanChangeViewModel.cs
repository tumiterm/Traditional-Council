// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         One line of a headman's recorded history, for display.

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.TraditionalLeaders
{
    /// <summary>
    /// One recorded change to a headman's standing, or a jurisdiction released, as shown to
    /// the user.
    /// </summary>
    /// <remarks>
    /// Read-only. Nothing in the application posts a history row - the service writes them
    /// alongside the change they describe - so this model carries no validation attributes
    /// and is never model-bound.
    /// </remarks>
    public class HeadsmanChangeViewModel
    {
        /// <summary>Gets or sets the change identifier.</summary>
        public Guid Id { get; set; }

        /// <summary>Gets or sets the headman the change belongs to.</summary>
        public Guid HeadsmanId { get; set; }

        /// <summary>Gets or sets what kind of change this is.</summary>
        public eHeadsmanChangeType ChangeType { get; set; }

        /// <summary>Gets or sets the change type's display name.</summary>
        public string What { get; set; }

        /// <summary>Gets or sets the value before the change.</summary>
        public string PreviousValue { get; set; }

        /// <summary>Gets or sets the value after the change.</summary>
        public string NewValue { get; set; }

        /// <summary>Gets or sets why the change was made.</summary>
        public string Reason { get; set; }

        /// <summary>Gets or sets the authority under which it was made.</summary>
        public string Authority { get; set; }

        /// <summary>Gets or sets the date the change took effect.</summary>
        public DateTime EffectiveOn { get; set; }

        /// <summary>Gets or sets who recorded the change.</summary>
        public string RecordedBy { get; set; }

        /// <summary>Gets or sets when the change was recorded.</summary>
        public DateTime RecordedOn { get; set; }
    }
}
