using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Domain.Entities.ViewModels
{
    public record TraditionalCouncilMemberViewModel
    {
        public Guid TraditionalCouncilId { get; set; }

        /// <summary>
        /// Gets or sets the date when the Traditional Council Member was appointed.
        /// </summary>
        public DateTime AppointmentDate { get; set; }

        /// <summary>
        /// Gets or sets additional notes or remarks about the Traditional Council Member.
        /// </summary>
        public string Notes { get; set; }

        /// <summary>
        /// Gets or sets the position of the Traditional Council Member.
        /// </summary>
        public eTraditionalCouncilMemberPosition Position { get; set; }
        public ContactDetails ContactDetails { get; set; }
        public Address Address { get; set; }

    }
}
