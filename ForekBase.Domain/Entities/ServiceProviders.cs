// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    04/Jun/2025 16:41 PM
// Purpose:         Defines the ServiceProviders.

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// A person or a business offering services: a trader registered in a village, an
    /// undertaker, a contractor engaged on a project.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This summary used to say "a company or organization providing services for a project",
    /// which is one of the four things that actually point at this record and the narrowest of
    /// them. A provider is also the business behind a spaza or hawker trading permit
    /// (<see cref="Trading.SpazaHawker.ServiceProvidersId"/>), the undertaker on a burial record
    /// (<see cref="BurialRecord.ServiceProvidersId"/>), and a subcontractor on a project
    /// (<see cref="ProjectSubcontractor.ServiceProviderId"/>). One record, four uses, which is
    /// why it is kept as one entity rather than split per module.
    /// </para>
    /// <para>
    /// <b>Where a provider belongs.</b> A provider registered in a village is that village's
    /// council's, and is confined to it exactly as a resident is - see
    /// <see cref="VillageId"/> and <see cref="TraditionalCouncilId"/>. A provider with no
    /// village is <i>shared</i>: every council in the tenant can see and engage it. That is
    /// deliberate and it is what the undertaker and the out-of-town contractor need, because
    /// requiring a village of them would mean inventing one. It follows the treatment already
    /// given to municipal wards and ward councillors, which are shared for the same reason:
    /// they are not any one council's property.
    /// </para>
    /// </remarks>
    public class ServiceProviders : IEntity
    {
        /// <summary>
        /// Gets or sets the unique identifier for the service provider.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// The village this provider is registered in, where it is registered in one.
        /// </summary>
        /// <remarks>
        /// Null means the provider is not registered under any one council and is shared - see
        /// the remarks on the class. It is nullable rather than required because the four
        /// things that point at a provider do not agree: a trading permit is granted in a
        /// village, while an undertaker or a contractor commonly is not in one at all.
        /// </remarks>
        public Guid? VillageId { get; set; }

        /// <summary>
        /// The village, for the screens that show where a provider trades.
        /// </summary>
        public Village Village { get; set; }

        /// <summary>
        /// The council this provider is registered under, derived from <see cref="VillageId"/>.
        /// </summary>
        /// <remarks>
        /// <para>
        /// A denormalisation, for the same reason <see cref="CommunityMember.TraditionalCouncilId"/>
        /// is one: the council query filter has to read a column on the row, and reaching it
        /// through the village navigation would make the scoping a side effect of EF's join.
        /// Stamped by <c>ApplicationDbContext.StampCouncilFromVillage</c> and cleared when the
        /// village is cleared; never set by a caller, a form or a view model.
        /// </para>
        /// <para>
        /// Null is not "unknown", it is "shared": the filter admits a null council for every
        /// user, which is how an undertaker stays usable by the council that needs them.
        /// </para>
        /// </remarks>
        public Guid? TraditionalCouncilId { get; set; }

        /// <summary>
        /// The resident who owns or runs this business, where the owner is somebody the
        /// register already holds.
        /// </summary>
        /// <remarks>
        /// Module 03's requirement 3 - do not hold a second copy of a person this system
        /// already has - applies here as much as it does to a council member. The owner of a
        /// village business is usually a resident, and <see cref="Trading.SpazaHawker"/>
        /// already links one. Nullable, because a provider may be a company rather than a
        /// person, or a person from outside the register.
        /// </remarks>
        public Guid? CommunityMemberId { get; set; }

        /// <summary>
        /// The owner's resident record, where there is one.
        /// </summary>
        public CommunityMember CommunityMember { get; set; }

        /// <summary>
        /// Gets or sets the name of the service provider organization or company.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets a brief description of the service provider's role or services.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Gets or sets the contact person's name at the service provider.
        /// </summary>
        public string ContactPerson { get; set; }

        /// <summary>
        /// Gets or sets a services provided by the service provider.
        /// </summary>
        public eServiceProviderType ServiceProviderType { get; set; }

        /// <summary>
        /// Gets or sets the business type provided by the service provider.
        /// </summary>
        public eBusinessType BusinessType { get; set; }

        /// <summary>
        /// Gets or sets the business registration number provided by the service provider.
        /// </summary>
        public string RegistrationNumber { get; set; }

        /// <summary>
        /// Gets or sets the years of experience by the service provider.
        /// </summary>
        public int YearsOfExperience { get; set; }

        /// <summary>
        /// Gets or sets the contact information of the service provider.
        /// </summary>
        public Guid ContactDetailsId { get; set; }

        /// <summary>
        /// Gets or sets the operational status of the service provider.
        /// </summary>
        public eServiceProviderOperationStatus OperationalStatus { get; set; } = eServiceProviderOperationStatus.Submitted;

        /// <summary>
        /// Gets or sets the admin remark pertaining to the upload or validity of the permit.
        /// </summary>
        public string? AdminRemark { get; set; }

        /// <summary>
        /// Gets or sets the associated contact details.
        /// </summary>
        public ContactDetails ContactDetails { get; set; }

        /// <summary>
        /// Gets or sets the opportunities created by this service provider under a specific project.
        /// </summary>
        public List<Opportunity> Opportunities { get; set; } = new List<Opportunity>();

        /// <summary>
        /// Gets or sets the operating license.
        /// </summary>
        public string? OperatingLicense { get; set; }

        #region IEntity

        /// <summary>
        /// The username or identifier of the user who created the village record.
        /// </summary>
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the village record was created.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The username or identifier of the user who last modified the village record.
        /// </summary>
        public string ModifiedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the village record was last modified.
        /// </summary>

        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Indicates whether the village record is currently active.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// The version identifier for tracking changes or updates to the village record.
        /// </summary>
        public string Version { get; set; } = "1.0.0";
        #endregion
    }
}

