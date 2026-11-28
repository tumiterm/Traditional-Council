// <copyright file="BeneficiaryService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Purpose:         Defines the BeneficiaryService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Utility;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Community
{
    /// <summary>
    /// Manages the beneficiaries nominated by a community member.
    /// </summary>
    public class BeneficiaryService : IBeneficiaryService
    {
        #region Fields

        /// <summary>Audit actor used when no user is attached to the request.</summary>
        private const string SystemActor = "System";

        /// <summary>Total share a member's beneficiaries may be allocated.</summary>
        private const decimal MaximumTotalShare = 100m;

        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<BeneficiaryService> _logger;
        private readonly IMapper _mapper;
        private readonly ICurrentUserContext _currentUser;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="BeneficiaryService"/> class.
        /// </summary>
        /// <param name="unitOfWork">The unit of work for data access and persistence.</param>
        /// <param name="logger">The logger used for logging operations.</param>
        /// <param name="mapper">The mapper used to build view models.</param>
        /// <param name="currentUser">Supplies the acting user for audit fields.</param>
        /// <exception cref="ArgumentNullException">Thrown if any argument is null.</exception>
        /// <remarks>
        /// The logger was previously typed <c>ILogger&lt;Beneficiary&gt;</c> — the entity
        /// rather than the service — so its log entries were filed under the wrong category.
        /// The dependency on <c>ICommunityMembersService</c> is gone: it was used only to
        /// confirm a member exists, and it loaded the whole member with five eager includes
        /// to answer a yes-or-no question.
        /// </remarks>
        public BeneficiaryService(
            IUnitOfWork unitOfWork,
            ILogger<BeneficiaryService> logger,
            IMapper mapper,
            ICurrentUserContext currentUser)
        {
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        /// <summary>
        /// Nominates a new beneficiary for a community member.
        /// </summary>
        /// <param name="beneficiaryViewModel">The beneficiary's details.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        public async Task<ValidationResponse> AddBeneficiaryAsync(BeneficiaryViewModel beneficiaryViewModel)
        {
            if (beneficiaryViewModel == null)
            {
                return new ValidationResponse("No beneficiary details were supplied.");
            }

            if (beneficiaryViewModel.CommunityMemberId == Guid.Empty)
            {
                return new ValidationResponse("A community member must be selected.");
            }

            var validation = ValidateDetails(beneficiaryViewModel);
            if (validation.IsError)
            {
                _logger.LogInformation(
                    "Rejected beneficiary for member {MemberId}: {Reason}",
                    beneficiaryViewModel.CommunityMemberId, validation.ErrorDescription);
                return validation;
            }

            try
            {
                var memberId = beneficiaryViewModel.CommunityMemberId;

                // A cheap existence check and a cheap projection of the one field needed,
                // instead of loading the member and all its children.
                var memberIdNumbers = await _unitOfWork.CommunityMembers
                    .GetAllByAsync<CommunityMember, string>(
                        filter: m => m.Id == memberId,
                        selector: m => m.IDNumber);

                if (memberIdNumbers == null || memberIdNumbers.Count == 0)
                {
                    return new ValidationResponse("That community member does not exist.");
                }

                var idNumber = beneficiaryViewModel.IdNumber?.Trim();

                if (!string.IsNullOrWhiteSpace(idNumber) &&
                    string.Equals(memberIdNumbers.First(), idNumber, StringComparison.OrdinalIgnoreCase))
                {
                    return new ValidationResponse("A community member cannot be their own beneficiary.");
                }

                // Scoped to this member. The old check was global, so once a person had been
                // nominated by anyone they could never be nominated by anyone else — a child
                // could not be a beneficiary of both parents.
                if (!string.IsNullOrWhiteSpace(idNumber))
                {
                    var alreadyNominated = await _unitOfWork.Beneficiary.DoesEntityExistAsync<Beneficiary>(
                        b => b.CommunityMemberId == memberId && b.IdNumber == idNumber && b.IsActive);

                    if (alreadyNominated)
                    {
                        return new ValidationResponse("That person is already a beneficiary of this member.");
                    }
                }

                var share = beneficiaryViewModel.PercentageShare ?? 0m;

                var shareCheck = await CheckShareFitsAsync(memberId, share, null);
                if (shareCheck.IsError)
                {
                    return shareCheck;
                }

                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                var beneficiary = new Beneficiary
                {
                    Id = Guid.NewGuid(),
                    CommunityMemberId = memberId,
                    FirstName = beneficiaryViewModel.FirstName?.Trim(),
                    LastName = beneficiaryViewModel.LastName?.Trim(),
                    // Was hardcoded to the literal "N/A", discarding whatever the form supplied.
                    OtherNames = string.IsNullOrWhiteSpace(beneficiaryViewModel.OtherNames)
                        ? null
                        : beneficiaryViewModel.OtherNames.Trim(),
                    IdNumber = idNumber,
                    Gender = beneficiaryViewModel.Gender,
                    DateOfBirth = beneficiaryViewModel.DateOfBirth,
                    Relationship = beneficiaryViewModel.Relationship,
                    PercentageShare = share,
                    IsPrimary = beneficiaryViewModel.IsPrimary,
                    Notes = beneficiaryViewModel.Notes?.Trim(),
                    CreatedBy = actor,
                    CreatedOn = timestamp,
                    ModifiedBy = actor,
                    ModifiedOn = timestamp,
                    IsActive = true,
                };

                // The child records are only created when there is something to put in them.
                // They were created unconditionally, so a beneficiary captured without contact
                // details still produced an empty address row and an empty contact row.
                ApplyAddress(beneficiary, beneficiaryViewModel.Address, actor, timestamp);
                ApplyContact(beneficiary, beneficiaryViewModel.ContactNumber, beneficiaryViewModel.Email, actor, timestamp);

                await _unitOfWork.Beneficiary.CreateEntityAsync(beneficiary);

                if (beneficiary.IsPrimary)
                {
                    await DemoteOtherPrimariesAsync(memberId, beneficiary.Id, actor, timestamp);
                }

                await _unitOfWork.SaveChangesAsync();

                beneficiaryViewModel.Id = beneficiary.Id;

                _logger.LogInformation(
                    "Added beneficiary {BeneficiaryId} ({Share}%) for member {MemberId}.",
                    beneficiary.Id, share, memberId);

                return new ValidationResponse { Message = "Beneficiary added." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add a beneficiary for member {MemberId}.",
                    beneficiaryViewModel.CommunityMemberId);
                return new ValidationResponse("An unexpected error occurred while adding the beneficiary.");
            }
        }

        /// <summary>
        /// Retrieves a beneficiary by identifier.
        /// </summary>
        /// <param name="id">The beneficiary identifier.</param>
        /// <returns>The beneficiary, or <see langword="null"/> if no such beneficiary exists.</returns>
        /// <remarks>
        /// Returns null rather than throwing a guard-clause exception, which used to surface
        /// an unknown id as a 500.
        /// </remarks>
        public async Task<BeneficiaryViewModel> GetBeneficiaryByIdAsync(Guid id)
        {
            if (id == Guid.Empty)
            {
                return null;
            }

            try
            {
                var beneficiary = await _unitOfWork.Beneficiary.GetEntityAsync<Beneficiary>(
                    b => b.Id == id, includes: "Address,Contact");

                return beneficiary == null ? null : _mapper.Map<BeneficiaryViewModel>(beneficiary);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve beneficiary {BeneficiaryId}.", id);
                return null;
            }
        }

        /// <summary>
        /// Retrieves the active beneficiaries nominated by a community member.
        /// </summary>
        /// <param name="mainMemberId">The nominating member's identifier.</param>
        /// <returns>The member's beneficiaries, primary first, or an empty collection.</returns>
        /// <remarks>
        /// Returns an empty collection rather than throwing. It previously threw
        /// <see cref="ArgumentException"/> for an empty id, <see cref="KeyNotFoundException"/>
        /// when the member did not exist and <see cref="InvalidOperationException"/> on a
        /// mapping failure, which made exceptions the normal control flow for a read, and
        /// loaded the whole member with five includes purely to check it existed.
        /// </remarks>
        public async Task<ICollection<BeneficiaryViewModel>> GetBeneficiariesByMainMemberIdAsync(Guid mainMemberId)
        {
            if (mainMemberId == Guid.Empty)
            {
                _logger.LogWarning("GetBeneficiariesByMainMemberIdAsync called with an empty member id.");
                return new List<BeneficiaryViewModel>();
            }

            try
            {
                var beneficiaries = await _unitOfWork.Beneficiary.GetAllAsync<Beneficiary>(
                    filter: b => b.CommunityMemberId == mainMemberId && b.IsActive,
                    sort: q => q.OrderByDescending(b => b.IsPrimary).ThenBy(b => b.LastName),
                    includes: "Address,Contact");

                return beneficiaries == null || beneficiaries.Count == 0
                    ? new List<BeneficiaryViewModel>()
                    : _mapper.Map<List<BeneficiaryViewModel>>(beneficiaries);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve beneficiaries for member {MemberId}.", mainMemberId);
                return new List<BeneficiaryViewModel>();
            }
        }

        /// <summary>
        /// Returns the total share already allocated by a member, and what remains.
        /// </summary>
        /// <param name="mainMemberId">The nominating member's identifier.</param>
        /// <param name="cancellationToken">A token to observe while querying.</param>
        /// <returns>The allocated and remaining share.</returns>
        public async Task<(decimal Allocated, decimal Remaining)> GetShareSummaryAsync(
            Guid mainMemberId,
            CancellationToken cancellationToken = default)
        {
            var allocated = await GetAllocatedShareAsync(mainMemberId, null, cancellationToken).ConfigureAwait(false);
            return (allocated, MaximumTotalShare - allocated);
        }

        /// <summary>
        /// Updates an existing beneficiary.
        /// </summary>
        /// <param name="beneficiaryViewModel">The updated details.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>
        /// Fields are copied explicitly. The previous implementation used
        /// <c>_mapper.Map(vm, entity)</c>, which had to turn the view model's flat address
        /// string into an <c>Address</c> entity, and its guard clause checked the view model
        /// while naming the entity, so a missing beneficiary was never caught. It also saved
        /// twice.
        /// </remarks>
        public async Task<ValidationResponse> UpdateBeneficiaryAsync(BeneficiaryViewModel beneficiaryViewModel)
        {
            if (beneficiaryViewModel == null || beneficiaryViewModel.Id == Guid.Empty)
            {
                return new ValidationResponse("A beneficiary must be identified.");
            }

            var validation = ValidateDetails(beneficiaryViewModel);
            if (validation.IsError)
            {
                return validation;
            }

            try
            {
                var beneficiary = await _unitOfWork.Beneficiary.GetEntityAsync<Beneficiary>(
                    b => b.Id == beneficiaryViewModel.Id,
                    includes: "Address,Contact",
                    asNoTracking: false);

                if (beneficiary == null)
                {
                    return new ValidationResponse("Beneficiary not found.");
                }

                var share = beneficiaryViewModel.PercentageShare ?? 0m;

                // Excludes this beneficiary's own current share, so raising it from 20 to 30
                // is checked against the other 70, not against 90.
                var shareCheck = await CheckShareFitsAsync(beneficiary.CommunityMemberId, share, beneficiary.Id);
                if (shareCheck.IsError)
                {
                    return shareCheck;
                }

                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                beneficiary.FirstName = beneficiaryViewModel.FirstName?.Trim();
                beneficiary.LastName = beneficiaryViewModel.LastName?.Trim();
                beneficiary.OtherNames = string.IsNullOrWhiteSpace(beneficiaryViewModel.OtherNames)
                    ? null
                    : beneficiaryViewModel.OtherNames.Trim();
                beneficiary.IdNumber = beneficiaryViewModel.IdNumber?.Trim();
                beneficiary.Gender = beneficiaryViewModel.Gender;
                beneficiary.DateOfBirth = beneficiaryViewModel.DateOfBirth;
                beneficiary.Relationship = beneficiaryViewModel.Relationship;
                beneficiary.PercentageShare = share;
                beneficiary.IsPrimary = beneficiaryViewModel.IsPrimary;
                beneficiary.Notes = beneficiaryViewModel.Notes?.Trim();
                beneficiary.ModifiedBy = actor;
                beneficiary.ModifiedOn = timestamp;

                ApplyAddress(beneficiary, beneficiaryViewModel.Address, actor, timestamp);
                ApplyContact(beneficiary, beneficiaryViewModel.ContactNumber, beneficiaryViewModel.Email, actor, timestamp);

                if (beneficiary.IsPrimary)
                {
                    await DemoteOtherPrimariesAsync(beneficiary.CommunityMemberId, beneficiary.Id, actor, timestamp);
                }

                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Updated beneficiary {BeneficiaryId}.", beneficiary.Id);

                return new ValidationResponse { Message = "Beneficiary updated." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update beneficiary {BeneficiaryId}.", beneficiaryViewModel.Id);
                return new ValidationResponse("An error occurred while updating the beneficiary.");
            }
        }

        /// <summary>
        /// Removes a beneficiary from a member's nominations.
        /// </summary>
        /// <param name="id">The beneficiary to remove.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>
        /// There was no way to remove a beneficiary at all — neither the service nor the
        /// controller offered one, so a mistake was permanent. Deactivated rather than
        /// deleted, so the nomination history survives.
        /// </remarks>
        public async Task<ValidationResponse> RemoveBeneficiaryAsync(Guid id)
        {
            if (id == Guid.Empty)
            {
                return new ValidationResponse("A beneficiary must be identified.");
            }

            try
            {
                var beneficiary = await _unitOfWork.Beneficiary.GetEntityAsync<Beneficiary>(
                    b => b.Id == id, asNoTracking: false);

                if (beneficiary == null)
                {
                    return new ValidationResponse("Beneficiary not found.");
                }

                if (!beneficiary.IsActive)
                {
                    return new ValidationResponse { Message = "That beneficiary has already been removed." };
                }

                beneficiary.IsActive = false;
                beneficiary.IsPrimary = false;
                beneficiary.ModifiedBy = GetActor();
                beneficiary.ModifiedOn = DateTime.UtcNow;

                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Removed beneficiary {BeneficiaryId}.", id);

                return new ValidationResponse { Message = "Beneficiary removed." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to remove beneficiary {BeneficiaryId}.", id);
                return new ValidationResponse("An error occurred while removing the beneficiary.");
            }
        }

        #region Private Methods

        /// <summary>
        /// Validates the details supplied for a beneficiary.
        /// </summary>
        private static ValidationResponse ValidateDetails(BeneficiaryViewModel model)
        {
            // Shares the rules with every other person record. This previously checked only
            // that the ID matched 13 digits with no check digit, so an invented number passed,
            // and a foreign beneficiary with a passport could not be captured at all.
            var person = PersonValidation.ValidateNames(
                model.FirstName,
                model.LastName,
                model.IdNumber,
                isForeignNational: false,
                requireIdNumber: false);

            if (person.IsError)
            {
                return person;
            }

            if (!Enum.IsDefined(typeof(eRelationshipType), model.Relationship))
            {
                return new ValidationResponse("A valid relationship must be selected.");
            }

            // PercentageShare is decimal?, and a null never satisfies <= 0 or > 100 in C#, so
            // the previous range check let a beneficiary through with no share at all.
            if (!model.PercentageShare.HasValue)
            {
                return new ValidationResponse("A percentage share is required.");
            }

            if (model.PercentageShare.Value <= 0 || model.PercentageShare.Value > MaximumTotalShare)
            {
                return new ValidationResponse("Percentage share must be greater than 0 and no more than 100.");
            }

            if (model.DateOfBirth.HasValue && model.DateOfBirth.Value.Date > DateTime.UtcNow.Date)
            {
                return new ValidationResponse("Date of birth cannot be in the future.");
            }

            return new ValidationResponse();
        }

        /// <summary>
        /// Confirms a share fits within what the member has left to allocate.
        /// </summary>
        /// <remarks>
        /// Nothing enforced this, so a member's beneficiaries could be allocated any total at
        /// all — five beneficiaries at 100% each was accepted.
        /// </remarks>
        private async Task<ValidationResponse> CheckShareFitsAsync(Guid memberId, decimal share, Guid? excludeBeneficiaryId)
        {
            var allocated = await GetAllocatedShareAsync(memberId, excludeBeneficiaryId, CancellationToken.None)
                .ConfigureAwait(false);

            if (allocated + share > MaximumTotalShare)
            {
                var remaining = MaximumTotalShare - allocated;

                return new ValidationResponse(
                    $"That would allocate {allocated + share}% in total. This member has {remaining}% left to allocate.");
            }

            return new ValidationResponse();
        }

        /// <summary>
        /// Sums the share already allocated by a member, optionally excluding one beneficiary.
        /// </summary>
        private async Task<decimal> GetAllocatedShareAsync(
            Guid memberId,
            Guid? excludeBeneficiaryId,
            CancellationToken cancellationToken)
        {
            var shares = await _unitOfWork.Beneficiary.GetAllByAsync<Beneficiary, decimal?>(
                filter: b => b.CommunityMemberId == memberId
                             && b.IsActive
                             && (excludeBeneficiaryId == null || b.Id != excludeBeneficiaryId),
                selector: b => b.PercentageShare,
                cancellationToken: cancellationToken).ConfigureAwait(false);

            return shares?.Sum(s => s ?? 0m) ?? 0m;
        }

        /// <summary>
        /// Clears the primary flag on a member's other beneficiaries.
        /// </summary>
        /// <remarks>
        /// Nothing stopped several beneficiaries of the same member all being marked primary.
        /// </remarks>
        private async Task DemoteOtherPrimariesAsync(Guid memberId, Guid keepId, string actor, DateTime timestamp)
        {
            var others = await _unitOfWork.Beneficiary.GetAllAsync<Beneficiary>(
                filter: b => b.CommunityMemberId == memberId && b.Id != keepId && b.IsPrimary,
                asNoTracking: false);

            if (others == null)
            {
                return;
            }

            foreach (var other in others)
            {
                other.IsPrimary = false;
                other.ModifiedBy = actor;
                other.ModifiedOn = timestamp;
            }
        }

        /// <summary>
        /// Creates, updates or leaves the beneficiary's address according to what was supplied.
        /// </summary>
        private static void ApplyAddress(Beneficiary beneficiary, string streetLine, string actor, DateTime timestamp)
        {
            var value = string.IsNullOrWhiteSpace(streetLine) ? null : streetLine.Trim();

            if (value == null)
            {
                return;
            }

            if (beneficiary.Address != null)
            {
                beneficiary.Address.StreetLine = value;
                beneficiary.Address.ModifiedBy = actor;
                beneficiary.Address.ModifiedOn = timestamp;
                return;
            }

            var addressId = Guid.NewGuid();

            beneficiary.AddressId = addressId;
            beneficiary.Address = new Address
            {
                Id = addressId,
                StreetLine = value,
                AddressType = eAddressType.Residential,
                CreatedBy = actor,
                CreatedOn = timestamp,
                ModifiedBy = actor,
                ModifiedOn = timestamp,
            };
        }

        /// <summary>
        /// Creates, updates or leaves the beneficiary's contact details according to what was supplied.
        /// </summary>
        private static void ApplyContact(Beneficiary beneficiary, string phoneNumber, string email, string actor, DateTime timestamp)
        {
            var phone = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();
            var mail = string.IsNullOrWhiteSpace(email) ? null : email.Trim();

            if (phone == null && mail == null)
            {
                return;
            }

            if (beneficiary.Contact != null)
            {
                beneficiary.Contact.PhoneNumber = phone ?? beneficiary.Contact.PhoneNumber;
                beneficiary.Contact.Email = mail ?? beneficiary.Contact.Email;
                beneficiary.Contact.ModifiedBy = actor;
                beneficiary.Contact.ModifiedOn = timestamp;
                return;
            }

            var contactId = Guid.NewGuid();

            beneficiary.ContactId = contactId;
            beneficiary.Contact = new Contact
            {
                Id = contactId,
                PhoneNumber = phone ?? string.Empty,
                Email = mail ?? string.Empty,
                CreatedBy = actor,
                CreatedOn = timestamp,
                ModifiedBy = actor,
                ModifiedOn = timestamp,
            };
        }

        /// <summary>Returns the acting user for audit fields.</summary>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        #endregion
    }
}
