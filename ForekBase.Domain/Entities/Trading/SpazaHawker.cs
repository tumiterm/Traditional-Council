// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    03/Jul/2025 03:46 AM
// Purpose:         Defines the SpazaHawker Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities.Trading
{
    /// <summary>
    /// Represents a Spaza shop or Hawker entity with business and trading details.
    /// </summary>
    [Table("SpazaHawker", Schema = "Trading")]
    public class SpazaHawker : IEntity
    {
        /// <summary>
        /// Gets or sets the identifier for the associated community member.
        /// </summary>
        public Guid CommunityMemberId { get; set; }

        /// <summary>
        /// Gets or sets the identifier for the contact person.
        /// </summary>
        public Guid ContactId { get; set; }

        /// <summary>
        /// Gets or sets the identifier for the associated service provider.
        /// </summary>
        public Guid ServiceProvidersId { get; set; }

        /// <summary>
        /// Gets or sets the identifier for the business address.
        /// </summary>
        public Guid AddressId { get; set; }

        /// <summary>
        /// Gets or sets the unique code assigned to this Spaza or Hawker.
        /// </summary>
        public string Code { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether this is a new business.
        /// </summary>
        public bool IsNewBusiness { get; set; }

        /// <summary>
        /// Gets or sets the number of years the business has been trading.
        /// </summary>
        public int NumberOfYearsTrading { get; set; }

        /// <summary>
        /// Gets or sets the trading area or street where the business operates.
        /// </summary>
        [Display(Name = "Trading Area/Street")]
        public string TradingAreaStreet { get; set; }

        /// <summary>
        /// Gets or sets the size of the shop, if applicable.
        /// </summary>
        public string? ShopSize { get; set; }

        /// <summary>
        /// Gets or sets the site development plan, if available.
        /// </summary>
        public string? SiteDevelopmentPlan { get; set; }

        /// <summary>
        /// Gets or sets the list of business hours for the shop or hawker.
        /// </summary>
        public List<BusinessHour> BusinessHours { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether parking and drop-off facilities are required.
        /// </summary>
        public bool IsRequireParkingAndDropOff { get; set; }

        /// <summary>
        /// Gets or sets the identifier for the business ward.
        /// </summary>
        public Guid? WardId { get; set; }

        #region Uploads
        /// <summary>
        /// Gets or sets the CIPC (Companies and Intellectual Property Commission) document.
        /// This document typically verifies the company's legal registration.
        /// </summary>
        public string? CIPCDocument { get; set; }

        /// <summary>
        /// Gets or sets the lease agreement or deed.
        /// This document proves the business's physical address or property ownership.
        /// </summary>
        public string? LeaseAgreementOrDeed { get; set; }

        /// <summary>
        /// Gets or sets the tax clearance certificate.
        /// This is usually issued by the revenue authority to confirm that the entity's tax affairs are in order.
        /// </summary>
        public string? TaxClearance { get; set; }

        /// <summary>
        /// Gets or sets the banking confirmation letter.
        /// This document confirms the existence of a bank account in the company's name.
        /// </summary>
        public string? BankingConfirmationLetter { get; set; }

        #endregion

        #region Hawker

        /// <summary>
        /// Gets or sets the hawker permit number, if applicable.
        /// </summary>
        public string? PermitNumber { get; set; }

        /// <summary>
        /// Gets or sets the block demarcation number for hawker location, if applicable.
        /// </summary>
        public string? BlockDermacationNumber { get; set; }

        /// <summary>
        /// Gets or sets the type of goods or services traded by the hawker.
        /// </summary>
        public string TypeOfGoodsServicesTraded { get; set; }

        /// <summary>
        /// Gets or sets the number of days per week the hawker trades.
        /// </summary>
        public int NumberOfDaysPerWeek { get; set; }

        /// <summary>
        /// Gets or sets the facility type used by the hawker.
        /// </summary>
        public eFacility Facility { get; set; }

        /// <summary>
        /// Gets or sets the written motivation provided by the hawker for trading.
        /// </summary>
        public string WrittenMotivation { get; set; }

        #endregion

        /// <summary>
        /// Gets or sets the full address object for the business.
        /// </summary>
        public Address Address { get; set; }

        /// <summary>
        /// Gets or sets the associated service provider object.
        /// </summary>
        public ServiceProviders ServiceProvider { get; set; }

        /// <summary>
        /// Gets or sets the contact person details.
        /// </summary>
        public Contact Contact { get; set; }

        /// <summary>
        /// Gets or sets the associated community member object.
        /// </summary>
        public CommunityMember CommunityMember { get; set; }

        /// <summary>
        /// Gets or sets the status of the trading application.
        /// </summary>
        public eServiceProviderOperationStatus Status { get; set; }

        /// <summary>
        /// Gets or sets the Stand or ERF Number.
        /// </summary>
        public string StandErfNumber { get; set; }

        /// <summary>
        /// Gets or sets the associated ward object.
        /// </summary>
        public Ward Ward { get; set; }

        #region IEntity

        /// <summary>
        /// Gets or sets the unique identifier for the Business.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// The username or identifier of the user who created the Business record.
        /// </summary>
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the Business record was created.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The username or identifier of the user who last modified the Business record.
        /// </summary>
        public string ModifiedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the Business record was last modified.
        /// </summary>

        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Indicates whether the Business record is currently active.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// The version identifier for tracking changes or updates to the Business record.
        /// </summary>
        public string Version { get; set; } = "1.0.0";
        #endregion
    }

}
