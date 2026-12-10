// <copyright file="CircumcisionInitiateService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    22/06/2025 13:29 PM
// Purpose:         Defines the CircumcisionInitiateService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain;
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

namespace ForekBase.Application.Service.Initiation
{ 
    /// <summary>
    /// Service responsible for managing circumcision initiate operations.
    /// </summary>
    public class CircumcisionInitiateService : ICircumcisionInitiateService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<CircumcisionInitiateService> _logger;
        private readonly IMapper _mapper;
        private readonly ICurrentUserContext _currentUser;

        /// <summary>Recorded as the actor when no user is signed in.</summary>
        private const string SystemActor = "System";

        /// <summary>
        /// The youngest a person may be admitted to initiation.
        /// </summary>
        /// <remarks>
        /// Section 25 of the Customary Initiation Act 2 of 2021: no person under 16 may be
        /// admitted to an initiation school, and a person of 16 or 17 needs the written consent
        /// of a parent or legal guardian.
        /// </remarks>
        private const int MinimumAge = 16;

        /// <summary>The age from which a person consents for himself.</summary>
        private const int AgeOfMajority = 18;

        /// <summary>
        /// The refusal when the resident on the form is not one this user can see.
        /// </summary>
        /// <remarks>
        /// One message for two failures, as elsewhere: a resident who does not exist, and a
        /// resident of another council, who the council query filter makes non-existent here.
        /// This lookup is also where the initiate's own council comes from, so a resident this
        /// user cannot see is a resident this user cannot register.
        /// </remarks>
        private const string NoSuchMember =
            "That resident could not be found on your council's register. An initiate is "
            + "registered against the resident being initiated.";
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CircumcisionInitiateService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        /// <param name="currentUser">The signed-in user, for the audit columns.</param>
        public CircumcisionInitiateService(
            IUnitOfWork context,
            ILogger<CircumcisionInitiateService> logger,
            IMapper mapper,
            ICurrentUserContext currentUser)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        /// <summary>
        /// The signed-in user's name for the audit columns, or <c>"System"</c>.
        /// </summary>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;

            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> AddCircumcisionInitiateAsync(
            CircumcisionInitiateViewModel circumcisionInitiateViewModel,
            CancellationToken cancellationToken = default)
        {
            Guard.AgainstNull(circumcisionInitiateViewModel, nameof(circumcisionInitiateViewModel));

            if (circumcisionInitiateViewModel.CommunityMemberId == Guid.Empty)
            {
                return new ValidationResponse(NoSuchMember);
            }

            // Read as an entity through the council filter, rather than through the community
            // members service. Two reasons: the filter makes this the permission check as well
            // as the existence check, and the service's read path maps through an AutoMapper
            // profile that lives in the web project, so it returns nothing at all when this
            // service is exercised on its own.
            var member = await _context.CommunityMembers.GetEntityAsync<CommunityMember>(
                m => m.Id == circumcisionInitiateViewModel.CommunityMemberId,
                cancellationToken: cancellationToken);

            if (member == null)
            {
                _logger.LogInformation(
                    "Initiate registration refused: resident {MemberId} is not available to this user.",
                    circumcisionInitiateViewModel.CommunityMemberId);

                return new ValidationResponse(NoSuchMember);
            }

            // Active registrations only. The old check looked at the member alone, so a
            // withdrawn record barred a man from ever being registered again - and a man may
            // be registered a second time after an unsuccessful season.
            var alreadyRegistered = await _context.CircumcisionInitiates
                .DoesEntityExistAsync<CircumcisionInitiate>(
                    i => i.CommunityMemberId == member.Id && i.IsActive,
                    cancellationToken: cancellationToken);

            if (alreadyRegistered)
            {
                return new ValidationResponse("This resident is already registered as an initiate.");
            }

            var age = AgeOf(member);

            if (age == null)
            {
                return new ValidationResponse(
                    "That resident's date of birth is not recorded, and his identity number "
                    + "cannot be read, so his age cannot be established. An initiate's age "
                    + "decides whether he may be admitted at all.");
            }

            var eligibility = CheckEligibility(
                age.Value,
                circumcisionInitiateViewModel.IsParentalConsentGranted);

            if (eligibility.IsError)
            {
                _logger.LogWarning(
                    "Initiate registration refused on age: {Age} years, consent recorded {Consent}.",
                    age.Value,
                    circumcisionInitiateViewModel.IsParentalConsentGranted);

                return eligibility;
            }

            var school = await FindSchoolAsync(
                circumcisionInitiateViewModel.InitiationSchoolId,
                cancellationToken);

            if (school.IsError)
            {
                return school.Response;
            }

            var dates = ValidateInitiationDates(
                circumcisionInitiateViewModel.InitiationStartDate,
                circumcisionInitiateViewModel.InitiationEndDate);

            if (dates.IsError)
            {
                return dates;
            }

            try
            {
                var actor = GetActor();
                var now = DateTime.UtcNow;
                var key = Guid.NewGuid();

                var initiate = new CircumcisionInitiate
                {
                    Id = key,
                    CommunityMemberId = member.Id,
                    InitiationSchoolId = school.SchoolId,
                    DateRegistered = now,
                    InitiationStartDate = circumcisionInitiateViewModel.InitiationStartDate,
                    InitiationEndDate = circumcisionInitiateViewModel.InitiationEndDate,
                    IsParentalConsentGranted = circumcisionInitiateViewModel.IsParentalConsentGranted,
                    HasPaidInitiationFee = circumcisionInitiateViewModel.HasPaidInitiationFee,
                    MedicalExaminationFilePath = circumcisionInitiateViewModel.MedicalExaminationFilePath,

                    // Not from the form. A newly registered initiate has not been through
                    // anything yet; the outcome is SetInitiateOutcomeAsync's to record, and a
                    // fatality detail arrives with it.
                    Status = eInitiationOutcomes.Pending,
                    FatalityDetail = null,

                    CreatedBy = actor,
                    CreatedOn = now,
                    ModifiedBy = actor,
                    ModifiedOn = now,
                    IsActive = true,
                };

                await _context.CircumcisionInitiates.CreateEntityAsync(
                    initiate,
                    cancellationToken: cancellationToken);

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    _logger.LogError("Failed to save the initiate.");
                    return new ValidationResponse("Failed to save the initiate.");
                }

                circumcisionInitiateViewModel.Id = key;

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the initiate.");
                return new ValidationResponse("An unexpected error occurred while processing the request.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> UpdateCircumcisionInitiateAsync(
            CircumcisionInitiateViewModel circumcisionInitiateViewModel,
            CancellationToken cancellationToken = default)
        {
            Guard.AgainstNull(circumcisionInitiateViewModel, nameof(circumcisionInitiateViewModel));
            Guard.AgainstEmptyGuid(circumcisionInitiateViewModel.Id, nameof(circumcisionInitiateViewModel.Id));

            var dates = ValidateInitiationDates(
                circumcisionInitiateViewModel.InitiationStartDate,
                circumcisionInitiateViewModel.InitiationEndDate);

            if (dates.IsError)
            {
                return dates;
            }

            try
            {
                var initiate = await _context.CircumcisionInitiates.GetEntityAsync<CircumcisionInitiate>(
                    i => i.Id == circumcisionInitiateViewModel.Id,
                    asNoTracking: false,
                    cancellationToken: cancellationToken);

                // Checked, and checked on the right variable. The guard here read
                // Guard.AgainstNull(circumcisionInitiateViewModel, nameof(existingInitiationSchool)):
                // the name was the loaded entity's but the value tested was the view model's,
                // which is never null by this point, so a missing initiate walked past the
                // guard and dereferenced on the next line.
                if (initiate == null)
                {
                    _logger.LogInformation(
                        "Update refused: initiate {Id} was not found.",
                        circumcisionInitiateViewModel.Id);

                    return new ValidationResponse("That initiate could not be found.");
                }

                var school = await FindSchoolAsync(
                    circumcisionInitiateViewModel.InitiationSchoolId,
                    cancellationToken);

                if (school.IsError)
                {
                    return school.Response;
                }

                // Assigned one by one. This method called _mapper.Map(existingInitiate, model),
                // the stored row onto the incoming form - so nothing typed was written, and
                // only the status and the fatality detail survived, because they were copied
                // from a second view model afterwards. Neither belongs on an edit form, and
                // both are now set by SetInitiateOutcomeAsync.
                initiate.InitiationSchoolId = school.SchoolId;
                initiate.InitiationStartDate = circumcisionInitiateViewModel.InitiationStartDate;
                initiate.InitiationEndDate = circumcisionInitiateViewModel.InitiationEndDate;
                initiate.IsParentalConsentGranted = circumcisionInitiateViewModel.IsParentalConsentGranted;
                initiate.HasPaidInitiationFee = circumcisionInitiateViewModel.HasPaidInitiationFee;

                // Only when a new certificate was uploaded. An edit that posts no file must not
                // erase the one on record.
                if (!string.IsNullOrWhiteSpace(circumcisionInitiateViewModel.MedicalExaminationFilePath))
                {
                    initiate.MedicalExaminationFilePath =
                        circumcisionInitiateViewModel.MedicalExaminationFilePath;
                }

                initiate.ModifiedBy = GetActor();
                initiate.ModifiedOn = DateTime.UtcNow;

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    _logger.LogError("Failed to update the initiate.");
                    return new ValidationResponse("Failed to update the initiate.");
                }

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the initiate.");
                return new ValidationResponse("An error occurred while updating the initiate.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> SetInitiateOutcomeAsync(
            Guid id,
            eInitiationOutcomes outcome,
            string fatalityDetail,
            CancellationToken cancellationToken = default)
        {
            Guard.AgainstEmptyGuid(id, nameof(id));

            if (!Enum.IsDefined(typeof(eInitiationOutcomes), outcome))
            {
                _logger.LogInformation("Outcome refused: {Outcome} is not an outcome.", (int)outcome);
                return new ValidationResponse("That is not an initiation outcome.");
            }

            var detail = fatalityDetail?.Trim();

            // A fatality with nothing said about it is not a record of anything. This is the
            // one field in the module that a family, a municipality and a provincial house all
            // have an interest in, and it is the reason the register exists.
            if (outcome == eInitiationOutcomes.Fatality && string.IsNullOrWhiteSpace(detail))
            {
                return new ValidationResponse(
                    "A fatality has to be described. Record what happened before closing the "
                    + "initiate's record.");
            }

            try
            {
                var initiate = await _context.CircumcisionInitiates.GetEntityAsync<CircumcisionInitiate>(
                    i => i.Id == id,
                    asNoTracking: false,
                    cancellationToken: cancellationToken);

                if (initiate == null)
                {
                    return new ValidationResponse("That initiate could not be found.");
                }

                initiate.Status = outcome;

                // Cleared when the outcome is no longer a fatality, so a correction does not
                // leave a description of a death against a man who came home.
                initiate.FatalityDetail = outcome == eInitiationOutcomes.Fatality ? detail : null;

                initiate.ModifiedBy = GetActor();
                initiate.ModifiedOn = DateTime.UtcNow;

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    return new ValidationResponse("Failed to record the outcome.");
                }

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while recording the initiate's outcome.");
                return new ValidationResponse("An error occurred while recording the outcome.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> DeleteCircumcisionInitiateAsync(
            CircumcisionInitiateViewModel circumcisionInitiateViewModel,
            CancellationToken cancellationToken = default)
        {
            Guard.AgainstNull(circumcisionInitiateViewModel, nameof(circumcisionInitiateViewModel));
            Guard.AgainstEmptyGuid(circumcisionInitiateViewModel.Id, nameof(circumcisionInitiateViewModel.Id));

            try
            {
                var initiate = await _context.CircumcisionInitiates.GetEntityAsync<CircumcisionInitiate>(
                    i => i.Id == circumcisionInitiateViewModel.Id,
                    asNoTracking: false,
                    cancellationToken: cancellationToken);

                if (initiate == null)
                {
                    return new ValidationResponse("That initiate could not be found.");
                }

                if (!initiate.IsActive)
                {
                    return new ValidationResponse("That registration has already been withdrawn.");
                }

                // A fatality is not withdrawn. The register's purpose is that a death at an
                // initiation school is on record, and a soft delete would take it off every
                // screen that counts them.
                if (initiate.Status == eInitiationOutcomes.Fatality)
                {
                    return new ValidationResponse(
                        "A registration that records a fatality cannot be withdrawn. Correct the "
                        + "outcome first if it was recorded in error.");
                }

                // Written here, not delegated: Repository.DeleteEntityAsync is the soft-delete
                // path and its assignment is commented out, so it reported success and changed
                // nothing.
                initiate.IsActive = false;
                initiate.ModifiedBy = GetActor();
                initiate.ModifiedOn = DateTime.UtcNow;

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    _logger.LogError("Failed to withdraw the initiate's registration.");
                    return new ValidationResponse("Failed to withdraw the registration.");
                }

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while withdrawing the initiate's registration.");
                return new ValidationResponse("An error occurred while withdrawing the registration.");
            }
        }

        /// <inheritdoc />
        public async Task<IEnumerable<CircumcisionInitiateViewModel>> GetAllCircumcisionInitiatesAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                var initiates = await _context.CircumcisionInitiates.GetAllAsync<CircumcisionInitiate>(
                    includes: "CommunityMember,CommunityMember.Village,InitiationSchool",
                    cancellationToken: cancellationToken);

                if (initiates == null || !initiates.Any())
                {
                    _logger.LogInformation("No initiates found.");
                    return Enumerable.Empty<CircumcisionInitiateViewModel>();
                }

                return _mapper.Map<IEnumerable<CircumcisionInitiateViewModel>>(initiates);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving initiates.");
                throw;
            }
        }

        /// <inheritdoc />
        public async Task<CircumcisionInitiateViewModel> GetCircumcisionInitiateByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            Guard.AgainstEmptyGuid(id, nameof(id));

            try
            {
                var initiate = await _context.CircumcisionInitiates.GetEntityAsync<CircumcisionInitiate>(
                    i => i.Id == id,
                    includes: "CommunityMember,CommunityMember.Village,InitiationSchool",
                    cancellationToken: cancellationToken);

                if (initiate == null)
                {
                    return null;
                }

                return _mapper.Map<CircumcisionInitiateViewModel>(initiate);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the initiate.");
                throw;
            }
        }

        /// <inheritdoc />
        public async Task<string> GetMedicalExaminationStoredNameAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return null;
            }

            // Through the council filter, like every other read here: a clerk of another
            // council is answered nothing rather than handed a named young man's certificate.
            var names = await _context.CircumcisionInitiates
                .GetAllByAsync<CircumcisionInitiate, string>(
                    filter: i => i.Id == id,
                    selector: i => i.MedicalExaminationFilePath,
                    cancellationToken: cancellationToken);

            return names?.FirstOrDefault();
        }

        /// <summary>
        /// The resident's age, or <see langword="null"/> when it cannot be established.
        /// </summary>
        /// <param name="member">The resident being initiated.</param>
        /// <remarks>
        /// The date of birth is preferred over the identity number, which is the opposite of
        /// what this did. It read the number with <c>isSouthAfrican: true</c> hard-coded, so
        /// the "not yet configured for non-South Africans" refusal below it could never fire,
        /// and a number of the wrong length threw <see cref="ArgumentException"/> out of the
        /// helper into the catch, where it was reported as an unexpected error. A recorded date
        /// of birth is the better fact in any case, and it works for a resident with no South
        /// African number at all.
        /// </remarks>
        private static int? AgeOf(CommunityMember member)
        {
            var today = DateTime.UtcNow.Date;

            if (member.DateOfBirth != default && member.DateOfBirth.Date <= today)
            {
                return YearsBetween(member.DateOfBirth.Date, today);
            }

            if (member.IsForeigner
                || string.IsNullOrWhiteSpace(member.IDNumber)
                || member.IDNumber.Length != 13
                || !member.IDNumber.All(char.IsDigit))
            {
                return null;
            }

            if (!DateTime.TryParseExact(
                    member.IDNumber.Substring(0, 6),
                    "yyMMdd",
                    null,
                    System.Globalization.DateTimeStyles.None,
                    out var fromNumber))
            {
                return null;
            }

            if (fromNumber > today)
            {
                fromNumber = fromNumber.AddYears(-100);
            }

            return YearsBetween(fromNumber, today);
        }

        /// <summary>Whole years between two dates.</summary>
        /// <param name="from">The earlier date.</param>
        /// <param name="to">The later date.</param>
        private static int YearsBetween(DateTime from, DateTime to)
        {
            var years = to.Year - from.Year;

            return from > to.AddYears(-years) ? years - 1 : years;
        }

        /// <summary>
        /// Decides whether a person of this age may be admitted.
        /// </summary>
        /// <param name="age">The person's age in whole years.</param>
        /// <param name="consentGranted">Whether parental consent has been recorded.</param>
        /// <remarks>
        /// The rule this replaces refused everybody under 18 outright, which was wrong in both
        /// directions: it turned away 16- and 17-year-olds the Customary Initiation Act admits
        /// with consent, and it made <c>IsParentalConsentGranted</c> a column nothing could
        /// ever read, since the only people it applies to were already refused.
        /// </remarks>
        private static ValidationResponse CheckEligibility(int age, bool consentGranted)
        {
            if (age < MinimumAge)
            {
                return new ValidationResponse(
                    $"Unable to register an initiate under {MinimumAge}. The Customary "
                    + "Initiation Act sets that as the youngest age at which a person may be "
                    + "admitted to an initiation school.");
            }

            if (age < AgeOfMajority && !consentGranted)
            {
                return new ValidationResponse(
                    $"An initiate of {age} needs the written consent of a parent or legal "
                    + "guardian. Record the consent before registering him.");
            }

            return new ValidationResponse();
        }

        /// <summary>
        /// Checks the school an initiate is being placed at, where one is named.
        /// </summary>
        /// <param name="schoolId">The school from the form.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// The school to store - <see langword="null"/> when none was named - or the refusal.
        /// </returns>
        /// <remarks>
        /// Nothing checked this at all: an initiate could be placed at a school that does not
        /// exist, at a withdrawn one, or at one that has been rejected or suspended, which is
        /// the register's whole purpose inverted. A school in another council is a legitimate
        /// placement - a young man may be initiated across a boundary - but the lookup goes
        /// through the council filter, so it would come back missing. Until a council can see
        /// another's approved schools, placement is confined to the ones it can see, and the
        /// refusal says so rather than pretending the school is not there.
        /// </remarks>
        private async Task<(bool IsError, ValidationResponse Response, Guid? SchoolId)> FindSchoolAsync(
            Guid? schoolId,
            CancellationToken cancellationToken)
        {
            if (schoolId == null || schoolId == Guid.Empty)
            {
                return (false, new ValidationResponse(), null);
            }

            var school = await _context.InitiationSchool.GetEntityAsync<InitiationSchool>(
                s => s.Id == schoolId.Value,
                cancellationToken: cancellationToken);

            if (school == null)
            {
                return (
                    true,
                    new ValidationResponse(
                        "That initiation school could not be found on your council's register."),
                    null);
            }

            if (!school.IsActive)
            {
                return (
                    true,
                    new ValidationResponse("That initiation school has been withdrawn."),
                    null);
            }

            if (school.Status != eInitiationStatus.Approved)
            {
                return (
                    true,
                    new ValidationResponse(
                        $"That initiation school is {school.Status} and may not take initiates. "
                        + "Only an approved school may."),
                    null);
            }

            return (false, new ValidationResponse(), schoolId);
        }

        /// <summary>
        /// Validates an initiate's start and end dates.
        /// </summary>
        /// <param name="start">When the initiation began.</param>
        /// <param name="end">When it ended, or is expected to.</param>
        /// <remarks>
        /// Neither date was checked. An initiation that ends before it starts is the kind of
        /// row that is only noticed when somebody tries to count how long a season ran.
        /// </remarks>
        private static ValidationResponse ValidateInitiationDates(DateTime? start, DateTime? end)
        {
            if (end != null && start == null)
            {
                return new ValidationResponse(
                    "An initiation cannot have an end date without a start date.");
            }

            if (start != null && end != null && start > end)
            {
                return new ValidationResponse(
                    "An initiation cannot end before it starts.");
            }

            return new ValidationResponse();
        }
    }
}
