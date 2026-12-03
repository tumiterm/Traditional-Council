// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CouncillorHistoryEntryViewModel

#region Usings
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// One line of a councillor's history.
    /// </summary>
    /// <remarks>
    /// Requirement 31. Deliberately flat: it carries entries from two sources - recorded
    /// changes of standing and party, and ward assignments - so the screen can show one
    /// chronology rather than two lists the reader has to merge in their head.
    /// </remarks>
    public record CouncillorHistoryEntryViewModel
    {
        /// <summary>When it took effect.</summary>
        public DateTime On { get; set; }

        /// <summary>What kind of entry it is.</summary>
        public string What { get; set; }

        /// <summary>What changed, or what the assignment was.</summary>
        public string Detail { get; set; }

        /// <summary>Why, where a reason was recorded.</summary>
        public string? Reason { get; set; }

        /// <summary>Who recorded it.</summary>
        public string? RecordedBy { get; set; }
    }
}
