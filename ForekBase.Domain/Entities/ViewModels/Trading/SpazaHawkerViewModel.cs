// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    04/Jul/2025 00:28 AM
// Purpose:         Defines the SpazaHawkerViewModel

#region Usings
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.Trading;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.Trading
{
    /// <summary>
    /// Represents a Spaza shop or Hawker entity with business and trading details.
    /// </summary>
    public record SpazaHawkerViewModel
    {
        /// <summary>
        /// The unique identifier
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the identifier for the associated community member.
        /// </summary>
        public Guid CommunityMemberId { get; set; }

        /// <summary>
        /// Gets or sets the identifier for the contact person.
        /// </summary>
        public Guid ContactId { get; set; }

        /// <summary>
        /// Gets or sets the status of the trading application.
        /// </summary>
        public eServiceProviderOperationStatus Status { get; set; }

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

        /// <summary>
        /// Gets or sets the Stand or ERF Number.
        /// </summary>
        public string StandErfNumber { get; set; }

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

        #region Address
        /// <summary>
        /// Gets or sets the unique identifier for the address.
        /// </summary>
        public Guid AddressIdPk { get; set; }

        /// <summary>
        /// Gets or sets the postal code of the address.
        /// </summary>
        public int PostalCode { get; set; }

        /// <summary>
        /// Gets or sets the province where the address is located.
        /// </summary>
        public eProvince Province { get; set; }

        /// <summary>
        /// Gets or sets the type of address (e.g., Residential, Business).
        /// </summary>
        public eAddressType AddressType { get; set; }

        /// <summary>
        /// Gets or sets the street line of the address.
        /// </summary>
        public string StreetLine { get; set; }

        /// <summary>
        /// Gets or sets the city of the address. This field is optional.
        /// </summary>
        public string? city { get; set; }
        #endregion

        #region Contact
        public Guid ContactIdPk { get; set; }
        /// <summary>
        /// Gets or sets the primary phone number of the municipality.
        /// </summary>
        public string PhoneNumber { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the email address of the municipality.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the social media handle of the municipality (if applicable).
        /// </summary>
        public string? SocialMediaHandle { get; set; }

        /// <summary>
        /// Gets or sets the official website URL of the municipality.
        /// </summary>
        public string? Website { get; set; }
        #endregion

        #region Business Hours
        public DayOfWeek DayOfWeek { get; set; }
        public TimeSpan OpenTime {  get; set; }
        public TimeSpan CloseTime { get; set; }
        public Guid BusinessHourId { get; set; } = Guid.NewGuid();
        public bool IsClosed => OpenTime == CloseTime;
        #endregion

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

        #region Nav Props

        /// <summary>
        /// Gets or sets the associated ward object.
        /// </summary>
        public Ward Ward { get; set; }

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
        #endregion

        #region IFormFiles
        public IFormFile? SiteDevelopmentPlanFile { get; set; }
        public IFormFile? CIPCDocumentFile { get; set; }
        public IFormFile? LeaseAgreementOrDeedFile { get; set; }
        public IFormFile? TaxClearanceFile { get; set; }
        public IFormFile? BankingConfirmationLetterFile { get; set; }

        #endregion

        /// <summary>
        /// Constructor to initialise Business Hours with init values.
        /// </summary>
        public SpazaHawkerViewModel()
        {
            if (BusinessHours == null || !BusinessHours.Any())
            {
                BusinessHours = Enum.GetValues(typeof(DayOfWeek))
                    .Cast<DayOfWeek>()
                    .Select(day => new BusinessHour
                    {
                        Day = day,
                        OpenTime = TimeSpan.FromHours(8),
                        CloseTime = TimeSpan.FromHours(17),
                        Id = Guid.NewGuid()
                    }).ToList();
            }
        }
    }
}
