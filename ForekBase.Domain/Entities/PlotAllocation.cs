using System;
using System.ComponentModel.DataAnnotations;

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents the allocation of a plot to a tribe member.
    /// </summary>
    public class PlotAllocation
    {
        /// <summary>
        /// Unique identifier for the allocation.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Identifier of the tribe member to whom the plot is allocated.
        /// </summary>
        public Guid MemberId { get; set; }

        /// <summary>
        /// Date when the allocation started.
        /// </summary>
        public DateTime StartDate { get; set; }

        /// <summary>
        /// Date when the allocation ended, if applicable.
        /// </summary>
        public DateTime? EndDate { get; set; }

        /// <summary>
        /// Purpose of the allocation (e.g., "Farming", "Residence").
        /// </summary>
        public string Purpose { get; set; }

        /// <summary>
        /// Foreign key reference to the Traditional Council handling the allocation.
        /// </summary>
        public Guid TraditionalCouncilId { get; set; }

        /// <summary>
        /// Community approval status.
        /// </summary>
        public bool IsCommunityApproved { get; set; }

        /// <summary>
        /// Date when the community meeting/approval was done.
        /// </summary>
        public DateTime? CommunityMeetingDate { get; set; }

        /// <summary>
        /// Indicates whether the plot has been surveyed.
        /// </summary>
        public bool IsSurveyed { get; set; }

        /// <summary>
        /// Date the land was surveyed.
        /// </summary>
        public DateTime? SurveyDate { get; set; }

        /// <summary>
        /// Indicates whether the plot has been registered.
        /// </summary>
        public bool IsRegistered { get; set; }

        /// <summary>
        /// Registration number or reference.
        /// </summary>
        public string? RegistrationNumber { get; set; }

        /// <summary>
        /// Plot coordinates or description.
        /// </summary>
        [MaxLength(500)]
        public string? PlotDescription { get; set; }

        /// <summary>
        /// Plot size in square meters.
        /// </summary>
        public double? PlotSizeSqMeters { get; set; }

        /// <summary>
        /// Fee paid at the application stage.
        /// </summary>
        public decimal? ApplicationFee { get; set; }

        /// <summary>
        /// Fee paid at the allocation stage.
        /// </summary>
        public decimal? AllocationFee { get; set; }
        /// <summary>
        /// Overall status of the allocation (e.g., Pending, Approved, Declined, Cancelled).
        /// </summary>
        [MaxLength(50)]
        public string Status { get; set; } = "Pending";

        /// <summary>
        /// Any remarks or notes by the council or community.
        /// </summary>
        public string? Remarks { get; set; }

        // Navigation properties
        public virtual CommunityMember? CommunityMember { get; set; }
        public virtual TraditionalCouncil? TraditionalCouncil { get; set; }
    }
}
