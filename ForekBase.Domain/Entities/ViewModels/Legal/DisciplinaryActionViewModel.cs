// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    12/05/2025 02:01 AM
// Purpose:         Defines the DisciplinaryActionViewModel

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Domain.Entities.ViewModels.Legal
{
    /// <summary>
    /// Defines the DTO for the DisciplinaryAction instituted.
    /// </summary>
    public record DisciplinaryActionViewModel
    {
        /// <summary>
        /// Gets or sets the description of the action taken as a result of the disciplinary hearing.
        /// </summary>
        public string ActionTaken { get; set; }

        /// <summary>
        /// Gets or sets the date the disciplinary action was officially imposed.
        /// </summary>
        public DateTime DateImposed { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the hearing associated with this disciplinary action.
        /// </summary>
        public Guid HearingId { get; set; }

        /// <summary>
        /// Gets or sets the hearing associated with this disciplinary action.
        /// </summary>
        public Hearing Hearing { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the community member subjected to the disciplinary action.
        /// </summary>
        public Guid CommunityMemberId { get; set; }

        /// <summary>
        /// Gets or sets the community member associated with this disciplinary action.
        /// </summary>
        public CommunityMember CommunityMember { get; set; }


    }
}
