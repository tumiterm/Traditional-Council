// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CouncilMunicipalWardViewModel

#region Usings
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// A municipal electoral ward that a traditional council's communities fall within.
    /// </summary>
    public record CouncilMunicipalWardViewModel
    {
        /// <summary>The relationship's identifier.</summary>
        public Guid Id { get; set; }

        /// <summary>The municipal electoral ward.</summary>
        public Guid WardId { get; set; }

        /// <summary>The ward number.</summary>
        public int WardNumber { get; set; }

        /// <summary>The ward's name or description, where it has one.</summary>
        public string? WardDescription { get; set; }

        /// <summary>The municipality the ward belongs to.</summary>
        public string? MunicipalityName { get; set; }

        /// <summary>The council that declared it.</summary>
        public string? TraditionalCouncilName { get; set; }

        /// <summary>A note on the relationship.</summary>
        public string? Notes { get; set; }

        /// <summary>How many councillors currently hold this ward.</summary>
        public int CurrentCouncillors { get; set; }
    }
}
