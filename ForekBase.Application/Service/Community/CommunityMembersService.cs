// <copyright file="CommunityMembersService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    21/04/2025 18:11 PM
// Purpose:         Defines the CommunityMembersService Service

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Utility;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Community;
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
    /// Provides implementation for CommunityMembers-related operations.
    /// </summary>
    public class CommunityMembersService : ICommunityMembersService
    {
        #region Fields

        /// <summary>Navigation properties needed to build a complete view model.</summary>
        private const string MemberIncludes = "ContactDetails,Qualification,Address,Village,Ward";

        /// <summary>Audit actor used when no user is attached to the request.</summary>
        private const string SystemActor = "System";

        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<CommunityMembersService> _logger;
        private readonly IMapper _mapper;
        private readonly ICurrentUserContext _currentUser;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CommunityMembersService"/> class.
        /// </summary>
        /// <param name="unitOfWork">The unit of work for data access and persistence.</param>
        /// <param name="logger">The logger used for logging operations.</param>
        /// <param name="mapper">The mapper used to build view models.</param>
        /// <param name="currentUser">Supplies the acting user for audit fields.</param>
        /// <exception cref="ArgumentNullException">Thrown if any argument is null.</exception>
        public CommunityMembersService(
            IUnitOfWork unitOfWork,
            ILogger<CommunityMembersService> logger,
            IMapper mapper,
            ICurrentUserContext currentUser)
        {
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        /// <summary>
        /// Adds a new community member, together with the address, contact and qualification
        /// records that belong to them.
        /// </summary>
        /// <param name="request">The view model containing the community member's details.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        public async Task<ValidationResponse> AddCommunityMemberAsync(CommunityMemberViewModel request)
        {
            if (request == null)
            {
                return new ValidationResponse("No community member details were supplied.");
            }

            // Server-side validation. The controller's ModelState check had been commented
            // out, so malformed records could previously be persisted unchecked.
            var validation = ValidateMember(request);
            if (validation.IsError)
            {
                _logger.LogInformation(
                    "Rejected community member registration for {IDNumber}: {Reason}",
                    request.IDNumber, validation.ErrorDescription);
                return validation;
            }

            try
            {
                var idNumber = request.IDNumber.Trim();

                var exists = await _unitOfWork.CommunityMembers
                    .DoesEntityExistAsync<CommunityMember>(cm => cm.IDNumber == idNumber);

                if (exists)
                {
                    return new ValidationResponse($"A community member with ID number '{idNumber}' already exists.");
                }

                // Phase H. A resident's council is a fact about the village they live in, so
                // the village has to be one this user can actually see. Nothing checked that
                // the village existed at all before this, and the two ways it can fail arrive
                // at the same place: a village that is not there, and a village belonging to
                // another council, which the council query filter makes not there for a
                // confined user.
                //
                // Both are refused with one message, deliberately. Saying which of the two it
                // was would confirm that a village with that identifier exists and name the
                // council it belongs to, which is the disclosure being prevented. And both
                // were already refused at save time - by the foreign key, or by
                // RefuseCouncilEscape once the council had been stamped from the village - but
                // as a throw, which the catch below reports as "an unexpected error occurred".
                // That is untrue of the most expected outcome there is.
                if (!await _unitOfWork.Village.DoesEntityExistAsync<Village>(v => v.Id == request.VillageId))
                {
                    _logger.LogInformation(
                        "Rejected community member registration: village {VillageId} is not available to this user.",
                        request.VillageId);

                    return new ValidationResponse(
                        "That village could not be found. Choose a village of your own traditional council.");
                }

                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                // Ids are assigned explicitly so the caller's view model carries the new
                // member's id back, and so the foreign keys are set without relying on
                // fixup ordering.
                var memberId = request.Id == Guid.Empty ? Guid.NewGuid() : request.Id;
                var addressId = Guid.NewGuid();
                var contactId = Guid.NewGuid();
                var qualificationId = Guid.NewGuid();

                request.Id = memberId;

                var communityMember = new CommunityMember
                {
                    Id = memberId,
                    FullName = request.FullName?.Trim(),
                    LastName = request.LastName?.Trim(),
                    IDNumber = idNumber,
                    Title = request.Title,
                    Gender = request.Gender,
                    Race = request.Race,
                    DateOfBirth = request.DateOfBirth,
                    IsForeigner = request.IsForeigner,
                    IsDisabled = request.IsDisabled,
                    IsEmployed = request.IsEmployed,
                    Occupation = request.Occupation?.Trim(),
                    YearOfDwellership = request.YearOfOccupancy,
                    WardId = request.WardId,
                    VillageId = request.VillageId,
                    IsDeceased = false,

                    AddressId = addressId,
                    Address = new Address
                    {
                        Id = addressId,
                        StreetLine = request.StreetLine?.Trim(),
                        city = request.City?.Trim(),
                        Province = request.Province,
                        PostalCode = request.PostalCode,
                        AddressType = eAddressType.Residential,
                    },

                    ContactDetailsId = contactId,
                    ContactDetails = new ContactDetails
                    {
                        Id = contactId,
                        PrimaryCellphoneNumber = request.PhoneNumber?.Trim(),
                        // Previously the same number was written to both fields, which made
                        // the secondary number meaningless. Left null until supplied.
                        SecondaryCellphoneNumber = null,
                        Email = request.Email?.Trim(),
                    },

                    QualificationId = qualificationId,
                    Qualification = new Qualification
                    {
                        Id = qualificationId,
                        Name = request.QualificationName?.Trim(),
                        HighSchoolName = request.HighSchoolName?.Trim(),
                        HighestGradePassed = request.HighestGradePassed,
                        HasPostMatricQualification = request.HasPostMatricQualification,
                        Status = request.Status,
                        // Was the literal string "File". Left null until a document is
                        // actually uploaded.
                        QualificationFile = null,
                    },

                    // NOTE: registration no longer fabricates a Beneficiary naming the member
                    // as their own beneficiary. That created a junk row for every member, with
                    // no relationship, share or contact details set. Beneficiaries are added
                    // deliberately through BeneficiaryController.
                };

                StampCreated(communityMember, actor, timestamp);
                StampCreated(communityMember.Address, actor, timestamp);
                StampCreated(communityMember.Qualification, actor, timestamp);

                await _unitOfWork.CommunityMembers.CreateEntityAsync(communityMember);
                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Registered community member {MemberId} ({IDNumber}).", memberId, idNumber);

                return new ValidationResponse { Message = "Community member registered successfully." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add community member with ID number {IDNumber}.", request.IDNumber);
                return new ValidationResponse("An unexpected error occurred while registering the community member.");
            }
        }

        /// <summary>
        /// Soft-deletes a community member by marking the record inactive.
        /// </summary>
        /// <param name="id">The unique identifier of the community member.</param>
        /// <returns><see langword="true"/> if the member was found and deactivated.</returns>
        /// <remarks>
        /// Previously threw <see cref="NotImplementedException"/>. Community members are
        /// referenced by burials, levies, plots and opportunities, so the record is
        /// deactivated rather than removed — a hard delete would either fail on the foreign
        /// keys or orphan history.
        /// </remarks>
        public async Task<bool> DeleteCommunityMemberAsync(Guid id)
        {
            if (id == Guid.Empty)
            {
                _logger.LogWarning("DeleteCommunityMemberAsync called with an empty id.");
                return false;
            }

            try
            {
                var member = await _unitOfWork.CommunityMembers
                    .GetEntityAsync<CommunityMember>(cm => cm.Id == id, asNoTracking: false);

                if (member == null)
                {
                    _logger.LogInformation("Delete skipped: community member {MemberId} not found.", id);
                    return false;
                }

                if (!member.IsActive)
                {
                    return true;
                }

                member.IsActive = false;
                StampModified(member, GetActor(), DateTime.UtcNow);

                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Deactivated community member {MemberId}.", id);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to deactivate community member {MemberId}.", id);
                return false;
            }
        }

        /// <summary>
        /// Retrieves every living community member with their related details.
        /// </summary>
        /// <returns>All living community members, or an empty collection.</returns>
        /// <remarks>
        /// Unpaged, and used by several controllers to populate dropdowns. Prefer
        /// <see cref="GetCommunityMembersPagedAsync"/> for list screens and
        /// <see cref="GetCommunityMembersForSelectAsync"/> for dropdowns; both read far less.
        /// </remarks>
        public async Task<IEnumerable<CommunityMemberViewModel>> GetAllCommunityMembersAsync()
        {
            try
            {
                var members = await _unitOfWork.CommunityMembers.GetAllAsync<CommunityMember>(
                    filter: cm => !cm.IsDeceased,
                    includes: MemberIncludes);

                if (members == null || members.Count == 0)
                {
                    return Enumerable.Empty<CommunityMemberViewModel>();
                }

                // Mapped rather than hand-projected. The previous hand projection read
                // m.Address.city, m.Qualification.* and m.ContactDetails.* with no null
                // guard, so a member missing any child row threw a NullReferenceException
                // and took the whole list down; it also left Address and ContactDetails
                // null on the result, which blanked the details view.
                return _mapper.Map<List<CommunityMemberViewModel>>(members);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve community members.");
                return Enumerable.Empty<CommunityMemberViewModel>();
            }
        }

        /// <summary>
        /// Retrieves one page of living community members, optionally filtered by a search term.
        /// </summary>
        /// <param name="pageNumber">The 1-based page number.</param>
        /// <param name="pageSize">The page size; clamped to a sane maximum.</param>
        /// <param name="searchTerm">Optional text matched against name, surname and ID number.</param>
        /// <param name="cancellationToken">A token to observe while querying.</param>
        /// <returns>The requested page together with its paging metadata.</returns>
        public async Task<PagedResult<CommunityMemberViewModel>> GetCommunityMembersPagedAsync(
            int pageNumber = 1,
            int pageSize = PagedResult<CommunityMemberViewModel>.DefaultPageSize,
            string searchTerm = null,
            CancellationToken cancellationToken = default)
        {
            var effectivePageSize = PagedResult<CommunityMemberViewModel>.ClampPageSize(pageSize);
            var effectivePageNumber = pageNumber < 1 ? 1 : pageNumber;

            try
            {
                var (items, totalCount) = await _unitOfWork.CommunityMembers.GetPagedAsync(
                    effectivePageNumber, effectivePageSize, searchTerm, cancellationToken);

                var viewModels = _mapper.Map<List<CommunityMemberViewModel>>(items);

                return new PagedResult<CommunityMemberViewModel>(
                    viewModels, totalCount, effectivePageNumber, effectivePageSize);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve page {PageNumber} of community members.", effectivePageNumber);
                return PagedResult<CommunityMemberViewModel>.Empty(effectivePageNumber, effectivePageSize);
            }
        }

        /// <summary>
        /// Retrieves a community member by their unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the community member.</param>
        /// <returns>The community member, or <see langword="null"/> if no such member exists.</returns>
        /// <remarks>
        /// Returns null for "not found" rather than throwing. The previous implementation
        /// did not check the query result before reading <c>member.Address.city</c>, so an
        /// unknown id produced a NullReferenceException and a 500.
        /// </remarks>
        public async Task<CommunityMemberViewModel> GetCommunityMemberByIdAsync(Guid id)
        {
            if (id == Guid.Empty)
            {
                _logger.LogWarning("GetCommunityMemberByIdAsync called with an empty id.");
                return null;
            }

            try
            {
                var member = await _unitOfWork.CommunityMembers.GetEntityAsync<CommunityMember>(
                    cm => cm.Id == id,
                    includes: MemberIncludes);

                if (member == null)
                {
                    _logger.LogInformation("Community member {MemberId} not found.", id);
                    return null;
                }

                return _mapper.Map<CommunityMemberViewModel>(member);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve community member {MemberId}.", id);
                return null;
            }
        }

        /// <summary>
        /// Retrieves a community member by their ID or passport number.
        /// </summary>
        /// <param name="idNumber">The ID number of the community member.</param>
        /// <returns>The community member, or <see langword="null"/> if no such member exists.</returns>
        /// <remarks>
        /// A search that finds nothing is an expected outcome, so this returns null instead
        /// of throwing. Previously a miss tripped a guard clause and surfaced as a 500, and
        /// the catch block rethrew <c>new Exception(ex.StackTrace)</c> — discarding the
        /// original exception's type, message and stack.
        /// </remarks>
        public async Task<CommunityMemberViewModel> GetCommunityMemberByIdNumberAsync(string idNumber)
        {
            if (string.IsNullOrWhiteSpace(idNumber))
            {
                _logger.LogWarning("GetCommunityMemberByIdNumberAsync called with no ID number.");
                return null;
            }

            var normalized = idNumber.Trim();

            try
            {
                var member = await _unitOfWork.CommunityMembers.GetEntityAsync<CommunityMember>(
                    cm => cm.IDNumber == normalized,
                    includes: "ContactDetails,Qualification,Address,Ward.Municipality,Village");

                if (member == null)
                {
                    _logger.LogInformation("No community member found for ID number {IDNumber}.", normalized);
                    return null;
                }

                return _mapper.Map<CommunityMemberViewModel>(member);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve community member by ID number {IDNumber}.", normalized);
                return null;
            }
        }

        /// <summary>
        /// Retrieves contact details for living, active members who have an email address or
        /// a cellphone number.
        /// </summary>
        /// <returns>The contactable members.</returns>
        /// <remarks>
        /// Now excludes deceased and deactivated members. It previously did not, so bulk
        /// email and SMS would have been addressed to deceased members.
        /// </remarks>
        public async Task<ICollection<ContactViewModel>> GetAllContactInfoAsync()
        {
            try
            {
                return await _unitOfWork.CommunityMembers.GetAllByAsync<CommunityMember, ContactViewModel>(
                    filter: m =>
                        !m.IsDeceased &&
                        m.IsActive &&
                        (!string.IsNullOrEmpty(m.ContactDetails.Email) ||
                         !string.IsNullOrEmpty(m.ContactDetails.PrimaryCellphoneNumber)),
                    selector: m => new ContactViewModel
                    {
                        Email = m.ContactDetails.Email,
                        CellphoneNumber = m.ContactDetails.PrimaryCellphoneNumber,
                    });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve community member contact details.");
                return new List<ContactViewModel>();
            }
        }

        /// <summary>
        /// Retrieves a lightweight list of living, active members.
        /// </summary>
        /// <returns>Identifier, first name and surname for each member.</returns>
        public async Task<ICollection<CommunityMemberPartialViewModel>> GetCommunityMembersPartialInfoAsync()
        {
            try
            {
                return await _unitOfWork.CommunityMembers.GetAllByAsync<CommunityMember, CommunityMemberPartialViewModel>(
                    filter: m => !m.IsDeceased && m.IsActive,
                    selector: m => new CommunityMemberPartialViewModel
                    {
                        Name = m.FullName,
                        LastName = m.LastName,
                        Id = m.Id,
                    });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve partial community member information.");
                return new List<CommunityMemberPartialViewModel>();
            }
        }

        /// <summary>
        /// Retrieves living, active members formatted for a selection control.
        /// </summary>
        /// <param name="cancellationToken">A token to observe while querying.</param>
        /// <returns>Members ordered by surname, then first name.</returns>
        /// <remarks>
        /// The display text is composed in memory. Interpolating <c>cm.Title</c> inside the
        /// projection made it part of the SQL, where the enum is its underlying integer — so
        /// dropdowns read "3 John Doe" instead of "Mr John Doe".
        /// </remarks>
        public async Task<IEnumerable<SelectViewModel>> GetCommunityMembersForSelectAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                var members = await _unitOfWork.CommunityMembers
                    .GetAllByAsync<CommunityMember, MemberNameProjection>(
                        filter: cm => !cm.IsDeceased && cm.IsActive,
                        selector: cm => new MemberNameProjection
                        {
                            Id = cm.Id,
                            Title = cm.Title,
                            FullName = cm.FullName,
                            LastName = cm.LastName,
                        },
                        sort: q => q.OrderBy(cm => cm.LastName).ThenBy(cm => cm.FullName),
                        cancellationToken: cancellationToken);

                if (members == null || members.Count == 0)
                {
                    return Enumerable.Empty<SelectViewModel>();
                }

                return members
                    .Select(m => new SelectViewModel
                    {
                        Id = m.Id,
                        DisplayText = BuildDisplayName(m.Title, m.FullName, m.LastName),
                    })
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve community members for selection.");
                return Enumerable.Empty<SelectViewModel>();
            }
        }

        /// <summary>
        /// Updates an existing community member and the address, contact and qualification
        /// records that belong to them.
        /// </summary>
        /// <param name="communityMemberViewModel">The updated details.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>
        /// <para>
        /// Fields are copied explicitly instead of through <c>_mapper.Map(vm, entity)</c>.
        /// That previous approach had three defects:
        /// </para>
        /// <list type="bullet">
        /// <item>
        /// The entity was loaded with no includes, and the flat view model fields
        /// (<c>City</c>, <c>StreetLine</c>, <c>Email</c>, <c>PhoneNumber</c>, the
        /// qualification fields) have no counterpart on <c>CommunityMember</c> — so edits to
        /// a member's address, contact details or qualification were silently discarded.
        /// </item>
        /// <item>
        /// The view model exposes <c>Ward</c>, <c>Village</c> and <c>Qualification</c> as
        /// full entities. Mapping them onto the tracked member put those unrelated rows into
        /// the Modified state, so saving a member rewrote its ward and village from
        /// potentially stale copies.
        /// </item>
        /// <item>
        /// It saved twice — <c>UpdateEntityAsync</c> commits internally, and the service then
        /// called <c>SaveChangesAsync</c> again.
        /// </item>
        /// </list>
        /// </remarks>
        public async Task<ValidationResponse> UpdateCommunityMemberAsync(CommunityMemberViewModel communityMemberViewModel)
        {
            if (communityMemberViewModel == null)
            {
                return new ValidationResponse("No community member details were supplied.");
            }

            if (communityMemberViewModel.Id == Guid.Empty)
            {
                return new ValidationResponse("A community member identifier is required.");
            }

            try
            {
                // Tracked, with children, so one SaveChanges persists the whole aggregate.
                var member = await _unitOfWork.CommunityMembers.GetEntityAsync<CommunityMember>(
                    cm => cm.Id == communityMemberViewModel.Id,
                    includes: "ContactDetails,Qualification,Address",
                    asNoTracking: false);

                if (member == null)
                {
                    _logger.LogWarning("Update failed: community member {MemberId} not found.", communityMemberViewModel.Id);
                    return new ValidationResponse("Community member not found.");
                }

                // Phase H, and the same refusal as registration: moving a resident between
                // villages is how their council changes, because the stamp re-derives it from
                // the new village. A move into a village this user cannot see would be a move
                // out of their own council - refused here, before anything on the record is
                // touched, rather than at the point the village is assigned.
                if (communityMemberViewModel.VillageId != Guid.Empty
                    && communityMemberViewModel.VillageId != member.VillageId
                    && !await _unitOfWork.Village.DoesEntityExistAsync<Village>(
                        v => v.Id == communityMemberViewModel.VillageId))
                {
                    _logger.LogInformation(
                        "Rejected community member update: village {VillageId} is not available to this user.",
                        communityMemberViewModel.VillageId);

                    return new ValidationResponse(
                        "That village could not be found. Choose a village of your own traditional council.");
                }

                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                // --- the member itself -------------------------------------------------
                member.FullName = communityMemberViewModel.FullName?.Trim() ?? member.FullName;
                member.LastName = communityMemberViewModel.LastName?.Trim() ?? member.LastName;
                member.Title = communityMemberViewModel.Title;
                member.Gender = communityMemberViewModel.Gender;
                member.Race = communityMemberViewModel.Race;
                member.DateOfBirth = communityMemberViewModel.DateOfBirth;
                member.IsForeigner = communityMemberViewModel.IsForeigner;
                member.IsDisabled = communityMemberViewModel.IsDisabled;
                member.IsEmployed = communityMemberViewModel.IsEmployed;
                member.Occupation = communityMemberViewModel.Occupation?.Trim();
                member.YearOfDwellership = communityMemberViewModel.YearOfOccupancy;
                member.IsDeceased = communityMemberViewModel.IsDeceased;

                // Only the foreign keys are touched for related aggregates, never the rows.
                if (communityMemberViewModel.WardId != Guid.Empty)
                {
                    member.WardId = communityMemberViewModel.WardId;
                }

                if (communityMemberViewModel.VillageId != Guid.Empty)
                {
                    member.VillageId = communityMemberViewModel.VillageId;
                }

                // --- address -----------------------------------------------------------
                if (member.Address != null)
                {
                    member.Address.StreetLine = communityMemberViewModel.StreetLine?.Trim() ?? member.Address.StreetLine;
                    member.Address.city = communityMemberViewModel.City?.Trim() ?? member.Address.city;
                    member.Address.Province = communityMemberViewModel.Province;

                    if (communityMemberViewModel.PostalCode > 0)
                    {
                        member.Address.PostalCode = communityMemberViewModel.PostalCode;
                    }

                    StampModified(member.Address, actor, timestamp);
                }

                // --- contact details ---------------------------------------------------
                if (member.ContactDetails != null)
                {
                    member.ContactDetails.Email = communityMemberViewModel.Email?.Trim() ?? member.ContactDetails.Email;
                    member.ContactDetails.PrimaryCellphoneNumber =
                        communityMemberViewModel.PhoneNumber?.Trim() ?? member.ContactDetails.PrimaryCellphoneNumber;
                }

                // --- qualification -----------------------------------------------------
                if (member.Qualification != null)
                {
                    member.Qualification.Name = communityMemberViewModel.QualificationName?.Trim() ?? member.Qualification.Name;
                    member.Qualification.HighSchoolName =
                        communityMemberViewModel.HighSchoolName?.Trim() ?? member.Qualification.HighSchoolName;
                    member.Qualification.HighestGradePassed = communityMemberViewModel.HighestGradePassed;
                    member.Qualification.HasPostMatricQualification = communityMemberViewModel.HasPostMatricQualification;
                    member.Qualification.Status = communityMemberViewModel.Status;

                    StampModified(member.Qualification, actor, timestamp);
                }

                StampModified(member, actor, timestamp);

                await _unitOfWork.SaveChangesAsync();

                _logger.LogInformation("Updated community member {MemberId}.", member.Id);

                return new ValidationResponse { Message = "Community member updated successfully." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update community member {MemberId}.", communityMemberViewModel.Id);
                return new ValidationResponse("An error occurred while updating the community member.");
            }
        }

        #region Private Methods

        /// <summary>
        /// Validates the details supplied for a new or updated member.
        /// </summary>
        /// <param name="request">The details to validate.</param>
        /// <returns>A failed response describing the first problem found, or a successful one.</returns>
        private static ValidationResponse ValidateMember(CommunityMemberViewModel request)
        {
            if (string.IsNullOrWhiteSpace(request.FullName))
            {
                return new ValidationResponse("First name is required.");
            }

            if (string.IsNullOrWhiteSpace(request.LastName))
            {
                return new ValidationResponse("Surname is required.");
            }

            if (string.IsNullOrWhiteSpace(request.IDNumber))
            {
                return new ValidationResponse("ID or passport number is required.");
            }

            // A South African ID is 13 digits with a Luhn check digit. Foreign nationals
            // carry a passport number instead, which has no such structure.
            if (!request.IsForeigner && !ValidationHelper.IsValidRsaIdentityNumber(request.IDNumber.Trim()))
            {
                return new ValidationResponse(
                    "That is not a valid South African ID number. Tick 'foreign national' to capture a passport number instead.");
            }

            if (!string.IsNullOrWhiteSpace(request.Email) && !ValidationHelper.IsValidEmailAddress(request.Email.Trim()))
            {
                return new ValidationResponse("That is not a valid email address.");
            }

            if (request.WardId == Guid.Empty)
            {
                return new ValidationResponse("A ward must be selected.");
            }

            if (request.VillageId == Guid.Empty)
            {
                return new ValidationResponse("A village must be selected.");
            }

            if (request.DateOfBirth == default)
            {
                return new ValidationResponse("Date of birth is required.");
            }

            if (request.DateOfBirth.Date > DateTime.UtcNow.Date)
            {
                return new ValidationResponse("Date of birth cannot be in the future.");
            }

            var currentYear = DateTime.UtcNow.Year;
            if (request.YearOfOccupancy != 0 &&
                (request.YearOfOccupancy < 1900 || request.YearOfOccupancy > currentYear))
            {
                return new ValidationResponse($"Year of occupancy must be between 1900 and {currentYear}.");
            }

            return new ValidationResponse();
        }

        /// <summary>
        /// Builds a human-readable display name from a title and names.
        /// </summary>
        private static string BuildDisplayName(eTitle title, string fullName, string lastName)
        {
            var titleText = ValidationHelper.GetEnumDisplayName(title);

            var parts = new[] { titleText, fullName?.Trim(), lastName?.Trim() }
                .Where(p => !string.IsNullOrWhiteSpace(p));

            return string.Join(" ", parts);
        }

        /// <summary>
        /// Returns the acting user for audit fields, falling back to the system actor.
        /// </summary>
        /// <remarks>
        /// Audit fields were previously hardcoded to "System" on every write, so the record
        /// never showed who captured or changed a member.
        /// </remarks>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        /// <summary>Stamps the creation and modification audit fields.</summary>
        private static void StampCreated(Domain.Entities.Common.IEntity entity, string actor, DateTime timestamp)
        {
            entity.CreatedBy = actor;
            entity.CreatedOn = timestamp;
            entity.ModifiedBy = actor;
            entity.ModifiedOn = timestamp;
            entity.IsActive = true;
            entity.Version = "1.0.0";
        }

        /// <summary>Stamps the modification audit fields.</summary>
        private static void StampModified(Domain.Entities.Common.IEntity entity, string actor, DateTime timestamp)
        {
            entity.ModifiedBy = actor;
            entity.ModifiedOn = timestamp;
        }

        /// <summary>
        /// Narrow projection used to build selection lists without loading whole members.
        /// </summary>
        public sealed class MemberNameProjection
        {
            /// <summary>Gets or sets the member identifier.</summary>
            public Guid Id { get; set; }

            /// <summary>Gets or sets the member's title.</summary>
            public eTitle Title { get; set; }

            /// <summary>Gets or sets the member's first name.</summary>
            public string FullName { get; set; }

            /// <summary>Gets or sets the member's surname.</summary>
            public string LastName { get; set; }
        }

        #endregion
    }
}
