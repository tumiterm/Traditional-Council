// <copyright file="InitiationSchoolService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    21/Jun/2025 11:39 AM
// Purpose:         Defines the InitiationSchoolService.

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
    /// Service responsible for managing initiation school operations.
    /// </summary>
    public class InitiationSchoolService : IInitiationSchoolService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<InitiationSchoolService> _logger;
        private readonly IMapper _mapper;
        private readonly ICurrentUserContext _currentUser;

        /// <summary>Recorded as the actor when no user is signed in.</summary>
        private const string SystemActor = "System";

        /// <summary>
        /// The refusal when the village on the form is not one this user can see.
        /// </summary>
        private const string NoSuchVillage =
            "That village could not be found. A school stands in a village of your own "
            + "traditional council, and the council it operates under is taken from the village.";
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="InitiationSchoolService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        /// <param name="currentUser">The signed-in user, for the audit columns.</param>
        public InitiationSchoolService(
            IUnitOfWork context,
            ILogger<InitiationSchoolService> logger,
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

        /// <summary>
        /// Indicates whether the village on the form is one this user may use.
        /// </summary>
        /// <param name="villageId">The village named by the form.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        private async Task<bool> MayUseVillageAsync(Guid villageId, CancellationToken cancellationToken)
            => villageId != Guid.Empty
                && await _context.Village.DoesEntityExistAsync<Village>(
                    v => v.Id == villageId,
                    cancellationToken: cancellationToken);

        /// <inheritdoc />
        public async Task<ValidationResponse> AddInitiationSchoolAsync(
            InitiationSchoolViewModel initiationSchoolViewModel,
            CancellationToken cancellationToken = default)
        {
            Guard.AgainstNull(initiationSchoolViewModel, nameof(initiationSchoolViewModel));

            var name = initiationSchoolViewModel.Name?.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                return new ValidationResponse("A school needs a name.");
            }

            if (!await MayUseVillageAsync(initiationSchoolViewModel.VillageId, cancellationToken))
            {
                _logger.LogInformation(
                    "School registration refused: village {VillageId} is not available to this user.",
                    initiationSchoolViewModel.VillageId);

                return new ValidationResponse(NoSuchVillage);
            }

            // Active schools only. The old check was Name == name over the whole register with
            // no regard for IsActive, so a withdrawn school held its name for ever and a
            // village could never re-register one under the name people know it by.
            var exists = await _context.InitiationSchool.DoesEntityExistAsync<InitiationSchool>(
                s => s.Name == name && s.IsActive,
                cancellationToken: cancellationToken);

            if (exists)
            {
                return new ValidationResponse("An initiation school with this name already exists.");
            }

            var practice = await CheckPracticeNumberAsync(
                initiationSchoolViewModel.PracticeNumber,
                excluding: null,
                cancellationToken);

            if (practice.IsError)
            {
                return practice;
            }

            var dates = ValidateOperatingPeriod(
                initiationSchoolViewModel.OperatingFrom,
                initiationSchoolViewModel.OperatingTo);

            if (dates.IsError)
            {
                return dates;
            }

            if (initiationSchoolViewModel.RegistrationFee < 0)
            {
                return new ValidationResponse("A registration fee cannot be negative.");
            }

            try
            {
                var actor = GetActor();
                var now = DateTime.UtcNow;
                var schoolId = Guid.NewGuid();
                var contactId = Guid.NewGuid();

                var initiationSchool = new InitiationSchool
                {
                    Id = schoolId,
                    Name = name,
                    VillageId = initiationSchoolViewModel.VillageId,
                    LeadInstructorName = initiationSchoolViewModel.LeadInstructorName,
                    OperatingFrom = initiationSchoolViewModel.OperatingFrom,
                    OperatingTo = initiationSchoolViewModel.OperatingTo,
                    MunicipalityId = initiationSchoolViewModel.MunicipalityId == Guid.Empty
                        ? null
                        : initiationSchoolViewModel.MunicipalityId,
                    PracticeNumber = initiationSchoolViewModel.PracticeNumber?.Trim(),
                    RegistrationFee = initiationSchoolViewModel.RegistrationFee,
                    AdminRemarks = initiationSchoolViewModel.AdminRemarks,

                    // None of these four come from the form. They used to: the register's own
                    // form posted Status, DateApproved, DateRegistered and ContactId straight
                    // through a two-way AutoMapper profile onto the stored row, so a school
                    // could register itself as already approved, and date the approval before
                    // it was registered.
                    Status = eInitiationStatus.Pending,
                    DateApproved = null,
                    DateRegistered = now,
                    ContactId = contactId,

                    Contact = new Contact
                    {
                        Id = contactId,
                        Email = initiationSchoolViewModel.Email,
                        PhoneNumber = initiationSchoolViewModel.PhoneNumber,
                        Name = $"{name}.ContactDetails",
                    },

                    CreatedBy = actor,
                    CreatedOn = now,
                    ModifiedBy = actor,
                    ModifiedOn = now,
                    IsActive = true,
                };

                // Only when a permit was actually uploaded. A row was created unconditionally,
                // so a school registered without one held a permit document whose FilePath was
                // null - a permit on the screen's count, and nothing behind the link.
                if (!string.IsNullOrWhiteSpace(initiationSchoolViewModel.FilePath))
                {
                    initiationSchool.PermitDocuments = new List<InitiationSchoolPermitDocument>
                    {
                        new InitiationSchoolPermitDocument
                        {
                            Id = Guid.NewGuid(),
                            InitiationSchoolId = schoolId,
                            Description = "Initial permit",
                            UploadedOn = now,
                            FilePath = initiationSchoolViewModel.FilePath,
                            CreatedBy = actor,
                            CreatedOn = now,
                            ModifiedBy = actor,
                            ModifiedOn = now,
                            IsActive = true,
                        }
                    };
                }

                await _context.InitiationSchool.CreateEntityAsync(
                    initiationSchool,
                    cancellationToken: cancellationToken);

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    _logger.LogError("Failed to save the initiation school.");
                    return new ValidationResponse("Failed to save the initiation school.");
                }

                initiationSchoolViewModel.Id = schoolId;

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the initiation school.");
                return new ValidationResponse("An error occurred while adding the initiation school.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> UpdateInitiationSchoolAsync(
            InitiationSchoolViewModel initiationSchoolViewModel,
            CancellationToken cancellationToken = default)
        {
            Guard.AgainstNull(initiationSchoolViewModel, nameof(initiationSchoolViewModel));
            Guard.AgainstEmptyGuid(initiationSchoolViewModel.Id, nameof(initiationSchoolViewModel.Id));

            var name = initiationSchoolViewModel.Name?.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                return new ValidationResponse("A school needs a name.");
            }

            if (!await MayUseVillageAsync(initiationSchoolViewModel.VillageId, cancellationToken))
            {
                return new ValidationResponse(NoSuchVillage);
            }

            var dates = ValidateOperatingPeriod(
                initiationSchoolViewModel.OperatingFrom,
                initiationSchoolViewModel.OperatingTo);

            if (dates.IsError)
            {
                return dates;
            }

            if (initiationSchoolViewModel.RegistrationFee < 0)
            {
                return new ValidationResponse("A registration fee cannot be negative.");
            }

            try
            {
                var school = await _context.InitiationSchool.GetEntityAsync<InitiationSchool>(
                    s => s.Id == initiationSchoolViewModel.Id,
                    includes: "Contact",
                    asNoTracking: false,
                    cancellationToken: cancellationToken);

                if (school == null)
                {
                    _logger.LogInformation(
                        "Update refused: school {Id} was not found.",
                        initiationSchoolViewModel.Id);

                    return new ValidationResponse("That initiation school could not be found.");
                }

                var duplicate = await _context.InitiationSchool.DoesEntityExistAsync<InitiationSchool>(
                    s => s.Name == name && s.IsActive && s.Id != school.Id,
                    cancellationToken: cancellationToken);

                if (duplicate)
                {
                    return new ValidationResponse("An initiation school with this name already exists.");
                }

                var practice = await CheckPracticeNumberAsync(
                    initiationSchoolViewModel.PracticeNumber,
                    excluding: school.Id,
                    cancellationToken);

                if (practice.IsError)
                {
                    return practice;
                }

                // Assigned one by one, and the four that decide a school's standing are not
                // among them. The whole view model used to be mapped onto this row - Id,
                // Status, DateApproved, DateRegistered, ContactId and every audit column
                // included - and then handed to the wrong repository's update method.
                school.Name = name;
                school.VillageId = initiationSchoolViewModel.VillageId;
                school.LeadInstructorName = initiationSchoolViewModel.LeadInstructorName;
                school.OperatingFrom = initiationSchoolViewModel.OperatingFrom;
                school.OperatingTo = initiationSchoolViewModel.OperatingTo;
                school.MunicipalityId = initiationSchoolViewModel.MunicipalityId == Guid.Empty
                    ? null
                    : initiationSchoolViewModel.MunicipalityId;
                school.PracticeNumber = initiationSchoolViewModel.PracticeNumber?.Trim();
                school.RegistrationFee = initiationSchoolViewModel.RegistrationFee;

                if (school.Contact != null)
                {
                    school.Contact.Email = initiationSchoolViewModel.Email;
                    school.Contact.PhoneNumber = initiationSchoolViewModel.PhoneNumber;
                    school.Contact.ModifiedBy = GetActor();
                    school.Contact.ModifiedOn = DateTime.UtcNow;
                }

                school.ModifiedBy = GetActor();
                school.ModifiedOn = DateTime.UtcNow;

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    _logger.LogError("Failed to update the initiation school.");
                    return new ValidationResponse("Failed to update the initiation school.");
                }

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the initiation school.");
                return new ValidationResponse("An error occurred while updating the initiation school.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> SetSchoolStatusAsync(
            Guid id,
            eInitiationStatus status,
            string adminRemarks,
            CancellationToken cancellationToken = default)
        {
            Guard.AgainstEmptyGuid(id, nameof(id));

            if (!Enum.IsDefined(typeof(eInitiationStatus), status))
            {
                _logger.LogInformation("Status change refused: {Status} is not a status.", (int)status);
                return new ValidationResponse("That is not an approval status.");
            }

            var remarks = adminRemarks?.Trim();

            // Turning a school down, or suspending one, is a decision somebody has to answer
            // for. An unexplained rejection is not reviewable and the applicant cannot act on
            // it; an approval needs no explanation.
            if ((status == eInitiationStatus.Rejected || status == eInitiationStatus.Suspended)
                && string.IsNullOrWhiteSpace(remarks))
            {
                return new ValidationResponse(
                    $"Give a reason when {(status == eInitiationStatus.Rejected ? "rejecting" : "suspending")} "
                    + "a school. The school is told what the remarks say.");
            }

            try
            {
                var school = await _context.InitiationSchool.GetEntityAsync<InitiationSchool>(
                    s => s.Id == id,
                    asNoTracking: false,
                    cancellationToken: cancellationToken);

                if (school == null)
                {
                    return new ValidationResponse("That initiation school could not be found.");
                }

                if (!school.IsActive)
                {
                    return new ValidationResponse(
                        "That initiation school has been withdrawn, so its approval cannot be changed.");
                }

                // A school with no permit on file is not approvable. The permit is the thing
                // being approved, and the register let a school reach Approved without one.
                if (status == eInitiationStatus.Approved)
                {
                    var hasPermit = await _context.InitiationSchoolPermitDocument
                        .DoesEntityExistAsync<InitiationSchoolPermitDocument>(
                            d => d.InitiationSchoolId == school.Id
                                && d.IsActive
                                && d.FilePath != null,
                            cancellationToken: cancellationToken);

                    if (!hasPermit)
                    {
                        return new ValidationResponse(
                            "That school holds no permit, so it cannot be approved. A permit is "
                            + "what an approval is given against.");
                    }
                }

                var wasApproved = school.Status == eInitiationStatus.Approved;

                school.Status = status;

                // Set here and only here. It is the one date that says a school may operate,
                // and it arrived from the form - so it could be dated before the registration,
                // or left behind after a rejection.
                //
                // A school already approved keeps the date it was approved on. Pressing approve
                // a second time is not a second approval, and re-dating it would quietly move
                // the day from which the school could operate - which is the date a
                // municipality asked to confirm a permit reads. Remarks can still be corrected
                // below either way.
                if (status == eInitiationStatus.Approved)
                {
                    if (!wasApproved || school.DateApproved == null)
                    {
                        school.DateApproved = DateTime.UtcNow;
                    }
                }
                else
                {
                    school.DateApproved = null;
                }

                if (!string.IsNullOrWhiteSpace(remarks))
                {
                    school.AdminRemarks = remarks;
                }

                school.ModifiedBy = GetActor();
                school.ModifiedOn = DateTime.UtcNow;

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    return new ValidationResponse("Failed to change the school's approval status.");
                }

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while changing the school's approval status.");
                return new ValidationResponse("An error occurred while changing the approval status.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> DeleteInitiationSchoolAsync(
            InitiationSchoolViewModel initiationSchoolViewModel,
            CancellationToken cancellationToken = default)
        {
            Guard.AgainstNull(initiationSchoolViewModel, nameof(initiationSchoolViewModel));
            Guard.AgainstEmptyGuid(initiationSchoolViewModel.Id, nameof(initiationSchoolViewModel.Id));

            try
            {
                var school = await _context.InitiationSchool.GetEntityAsync<InitiationSchool>(
                    s => s.Id == initiationSchoolViewModel.Id,
                    asNoTracking: false,
                    cancellationToken: cancellationToken);

                if (school == null)
                {
                    return new ValidationResponse("That initiation school could not be found.");
                }

                if (!school.IsActive)
                {
                    return new ValidationResponse("That initiation school has already been withdrawn.");
                }

                // A school holding initiates is not withdrawn out from under them. The
                // navigation was Cascade until this slice, so a hard delete would have taken
                // the initiates' records with it.
                var holdsInitiates = await _context.CircumcisionInitiates
                    .DoesEntityExistAsync<CircumcisionInitiate>(
                        i => i.InitiationSchoolId == school.Id
                            && i.IsActive
                            && i.Status == eInitiationOutcomes.Pending,
                        cancellationToken: cancellationToken);

                if (holdsInitiates)
                {
                    return new ValidationResponse(
                        "That school still has initiates whose initiation is not closed off. "
                        + "Record their outcomes, or move them, before withdrawing it.");
                }

                // Written here, not delegated: Repository.DeleteEntityAsync is the soft-delete
                // path and its assignment is commented out, so the call reported success and
                // the school reappeared on the next page load.
                school.IsActive = false;
                school.Status = eInitiationStatus.Suspended;
                school.ModifiedBy = GetActor();
                school.ModifiedOn = DateTime.UtcNow;

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    _logger.LogError("Failed to withdraw the initiation school.");
                    return new ValidationResponse("Failed to withdraw the initiation school.");
                }

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while withdrawing the initiation school.");
                return new ValidationResponse("An error occurred while withdrawing the initiation school.");
            }
        }

        /// <inheritdoc />
        public async Task<IEnumerable<InitiationSchoolViewModel>> GetAllInitiationSchoolsAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                var initiationSchools = await _context.InitiationSchool.GetAllAsync<InitiationSchool>(
                    includes: "Contact,Municipality,Village,Initiates,Initiates.CommunityMember,PermitDocuments",
                    cancellationToken: cancellationToken);

                if (initiationSchools == null || !initiationSchools.Any())
                {
                    _logger.LogInformation("No initiation schools found.");
                    return Enumerable.Empty<InitiationSchoolViewModel>();
                }

                return _mapper.Map<IEnumerable<InitiationSchoolViewModel>>(initiationSchools);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving initiation schools.");
                throw;
            }
        }

        /// <inheritdoc />
        public async Task<InitiationSchoolViewModel> GetInitiationSchoolByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            Guard.AgainstEmptyGuid(id, nameof(id));

            try
            {
                var school = await _context.InitiationSchool.GetEntityAsync<InitiationSchool>(
                    s => s.Id == id,
                    includes: "Contact,Municipality,Village,Initiates,Initiates.CommunityMember,PermitDocuments",
                    cancellationToken: cancellationToken);

                if (school == null)
                {
                    return null;
                }

                return _mapper.Map<InitiationSchoolViewModel>(school);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the initiation school.");
                throw;
            }
        }

        /// <inheritdoc />
        public async Task<IEnumerable<SelectViewModel>> GetInitiationSchoolsForSelectAsync(
            CancellationToken cancellationToken = default)
        {
            return await _context.InitiationSchool.GetAllByAsync<InitiationSchool, SelectViewModel>(
                selector: s => new SelectViewModel
                {
                    Id = s.Id,
                    DisplayText = s.Name
                },
                filter: s => s.IsActive && s.Status == eInitiationStatus.Approved,
                cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public async Task<string> GetPermitStoredNameAsync(
            Guid permitDocumentId,
            CancellationToken cancellationToken = default)
        {
            if (permitDocumentId == Guid.Empty)
            {
                return null;
            }

            // Reached through the school, which is council-scoped, so this answers nothing for
            // a permit belonging to another council: the inner join the navigation produces has
            // no school to join to, and the row drops out.
            var names = await _context.InitiationSchoolPermitDocument
                .GetAllByAsync<InitiationSchoolPermitDocument, string>(
                    filter: d => d.Id == permitDocumentId
                        && d.IsActive
                        && d.InitiationSchool != null,
                    selector: d => d.FilePath,
                    includes: "InitiationSchool",
                    cancellationToken: cancellationToken);

            return names?.FirstOrDefault();
        }

        /// <summary>
        /// Checks that a practice number is not already held by another school.
        /// </summary>
        /// <param name="practiceNumber">The number from the form.</param>
        /// <param name="excluding">The school being edited, where one is.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <remarks>
        /// A practice number is issued to one school by a municipality, and nothing checked it,
        /// so two schools could claim the same one and a municipality asked to confirm a permit
        /// would not know which school it had issued it to. It is optional, because a school is
        /// registered before the number comes through.
        /// </remarks>
        private async Task<ValidationResponse> CheckPracticeNumberAsync(
            string practiceNumber,
            Guid? excluding,
            CancellationToken cancellationToken)
        {
            var number = practiceNumber?.Trim();

            if (string.IsNullOrWhiteSpace(number))
            {
                return new ValidationResponse();
            }

            var held = await _context.InitiationSchool.DoesEntityExistAsync<InitiationSchool>(
                s => s.PracticeNumber == number
                    && s.IsActive
                    && (excluding == null || s.Id != excluding),
                cancellationToken: cancellationToken);

            return held
                ? new ValidationResponse("Another school already holds that practice number.")
                : new ValidationResponse();
        }

        /// <summary>
        /// Validates a school's operating period.
        /// </summary>
        /// <param name="from">The start of the period.</param>
        /// <param name="to">The end of the period.</param>
        /// <remarks>
        /// Neither date was checked, so a school could be recorded as operating until before it
        /// opened - and an initiate's season is read off these two dates.
        /// </remarks>
        private static ValidationResponse ValidateOperatingPeriod(DateTime? from, DateTime? to)
        {
            if (to != null && from == null)
            {
                return new ValidationResponse(
                    "A school cannot have an end to its operating period without a start.");
            }

            if (from != null && to != null && from > to)
            {
                return new ValidationResponse(
                    "A school's operating period cannot end before it begins.");
            }

            return new ValidationResponse();
        }
    }
}
