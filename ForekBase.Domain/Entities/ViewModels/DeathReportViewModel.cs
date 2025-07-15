// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/12/2025 12:26 PM
// Purpose:         Defines the DeathReport DTO

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Represents a reported death of a community member.
    /// </summary>
    public record DeathReportViewModel
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// The deceased community member.
        /// </summary>
        [Required]
        public Guid CommunityMemberId { get; set; }

        public CommunityMember CommunityMember { get; set; }

        /// <summary>
        /// Date and time of death.
        /// </summary>
        public DateTime DateOfDeath { get; set; }

        /// <summary>
        /// Optional notes or cause of death.
        /// </summary>
        public string Notes { get; set; }
        //public YardBurialApproval YardBurialApproval { get; set; }
        public Guid BurialRecordId { get; set; }
        public BurialRecord BurialRecord { get; set; }

        public Guid DeathReportId { get; set; }

        public DeathReport DeathReport { get; set; }

        /// <summary>
        /// Burial site used (if cemetery selected).
        /// </summary>
        public Guid? BurialSiteId { get; set; }

        public BurialSite BurialSite { get; set; }

        /// <summary>
        /// Date of actual burial.
        /// </summary>
        public DateTime BurialDate { get; set; }

        /// <summary>
        /// Any custom ceremony notes.
        /// </summary>
        public string CeremonyDetails { get; set; }

        /// <summary>
        /// Gets or Sets the burial type.
        /// </summary>
        public eBurialType BurialType { get; set; }
        public Guid? ServiceProvidersId { get; set; }
        public ServiceProviders ServiceProviders { get; set; }

        /// <summary>
        /// Burial preference - cemetery or home.
        /// </summary>
        public eBurialPreference BurialPreference { get; set; }


    }
}
