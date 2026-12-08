// <copyright file="ServiceProviderService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    06/Jun/2025 12:29 PM
// Purpose:         Defines the ServiceProviderService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.Projects;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Projects;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service
{
    /// <summary>
    /// Service responsible for managing service-provider operations.
    /// </summary>
    public class ServiceProviderService : IServiceProviderService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<ServiceProviderService> _logger;
        private readonly IMapper _mapper;
        private readonly ICurrentUserContext _currentUser;
        private readonly ICouncilContext _council;

        /// <summary>Recorded as the actor when no user is signed in.</summary>
        private const string SystemActor = "System";

        /// <summary>
        /// The refusal when the village on the form is not one this user can see.
        /// </summary>
        /// <remarks>
        /// One message for two different failures on purpose - a village that does not exist,
        /// and a village belonging to another council, which the council query filter makes
        /// non-existent for a confined user. Saying which it was would confirm that a village
        /// with that identifier exists and name the council it belongs to.
        /// </remarks>
        private const string NoSuchVillage =
            "That village could not be found. Choose a village of your own traditional council, "
            + "or leave the village blank for a provider that is not registered in one.";

        /// <summary>
        /// The refusal when a confined user tries to change whether a provider is shared.
        /// </summary>
        /// <remarks>
        /// <c>RefuseCouncilEscape</c> refuses this at the save in any case, which is where it
        /// has to be refused - but it refuses it by throwing, and a throw arrives at this
        /// service's catch and is reported as "an error occurred while updating the service
        /// provider". The person is told nothing about a rule they have just run into and
        /// which somebody else can act on for them. Found by driving the screen; the context
        /// guard stays, because it is the one that actually holds.
        /// </remarks>
        private const string CannotChangeSharing =
            "Whether a provider is shared between councils is set by an administrator who is not "
            + "confined to one council. Registering it in a village makes it that council's, and "
            + "clearing the village makes it every council's.";
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="ServiceProviderService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        /// <param name="currentUser">The signed-in user, for the audit columns.</param>
        /// <param name="council">The council the operation is confined to, if it is.</param>
        public ServiceProviderService(
            IUnitOfWork context,
            ILogger<ServiceProviderService> logger,
            IMapper mapper,
            ICurrentUserContext currentUser,
            ICouncilContext council)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
            _council = council ?? throw new ArgumentNullException(nameof(council));
        }

        /// <summary>
        /// The signed-in user's name for the audit columns, or <c>"System"</c>.
        /// </summary>
        /// <remarks>
        /// Every write here used to record <c>"System"</c> outright, so the audit columns said
        /// nothing about who did anything - requirement-level "record who performed each
        /// activity" with no record.
        /// </remarks>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;

            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        /// <summary>
        /// Turns an empty identifier into <see langword="null"/>.
        /// </summary>
        /// <param name="id">The identifier from the form.</param>
        /// <remarks>
        /// A form posts <see cref="Guid.Empty"/> for "nothing chosen", and an empty Guid in a
        /// nullable foreign key is not nothing - it is a pointer at a row that cannot exist,
        /// which the database refuses and which would read as a provider registered in a
        /// village rather than a shared one.
        /// </remarks>
        private static Guid? Normalise(Guid? id)
            => id == null || id == Guid.Empty ? null : id;

        /// <summary>
        /// Indicates whether the given village is one this user may register a provider in.
        /// </summary>
        /// <param name="villageId">The village on the form, or null for a shared provider.</param>
        /// <param name="cancellationToken">A token to cancel the lookup.</param>
        /// <returns><see langword="true"/> when the village is absent or visible.</returns>
        /// <remarks>
        /// <para>
        /// Absent is allowed and is not a mistake: a provider with no village is shared with
        /// every council, which is what an undertaker or an out-of-town contractor is. What is
        /// refused is naming a village this user cannot see.
        /// </para>
        /// <para>
        /// The visibility test is the village query filter itself, not a comparison this
        /// method makes. A confined user's <see cref="Village"/> set holds only their own
        /// council's villages, so another council's village is simply not there - and the
        /// same call is correct for an unconfined administrator, for whom every village is.
        /// </para>
        /// </remarks>
        private async Task<bool> MayUseVillageAsync(Guid? villageId, CancellationToken cancellationToken = default)
        {
            if (villageId == null || villageId == Guid.Empty)
            {
                return true;
            }

            return await _context.Village.DoesEntityExistAsync<Village>(
                v => v.Id == villageId.Value, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Asynchronously adds a new service provider to the database.
        /// </summary>
        /// <param name="serviceProviderViewModel">The view model containing the service provider details to add.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> AddServiceProviderAsync(ServiceProviderViewModel serviceProviderViewModel)
        {
            if (serviceProviderViewModel == null)
            {
                string errorMessage = string.Format("Input data is null");
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            if (string.IsNullOrWhiteSpace(serviceProviderViewModel.Name))
            {
                string errorMessage = "Service provider name is required";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            var name = serviceProviderViewModel.Name.Trim();

            // Active rows only. The check used to read every row, so a provider somebody had
            // deactivated held its name for ever and the only way past it was to invent a
            // different spelling. It is also only within what this user can see, which the
            // council filter now decides: two councils may each register a hardware shop of
            // the same name, and neither has any business being told about the other's.
            var exists = await _context.ServiceProvider.DoesEntityExistAsync<ServiceProviders>(
                sp => sp.Name == name && sp.IsActive);

            if (exists)
            {
                string errorMessage = "A service provider with this name is already registered.";
                _logger.LogInformation("Rejected service provider registration: duplicate name.");
                return new ValidationResponse(errorMessage);
            }

            try
            {
                // Where the provider trades decides which council it belongs to, so a village
                // this user cannot see is refused here rather than at the save, where it would
                // arrive as a throw and be reported as "an unexpected error occurred".
                if (!await MayUseVillageAsync(serviceProviderViewModel.VillageId))
                {
                    _logger.LogInformation(
                        "Rejected service provider registration: village {VillageId} is not available to this user.",
                        serviceProviderViewModel.VillageId);

                    return new ValidationResponse(NoSuchVillage);
                }

                // The owner, where one is named, has to be a resident this user can see - same
                // rule, same reason, and it is what keeps requirement 3's "no second copy of a
                // person" from being a link to somebody else's register.
                if (serviceProviderViewModel.CommunityMemberId != null
                    && serviceProviderViewModel.CommunityMemberId != Guid.Empty
                    && !await _context.CommunityMembers.DoesEntityExistAsync<CommunityMember>(
                        c => c.Id == serviceProviderViewModel.CommunityMemberId.Value))
                {
                    _logger.LogInformation(
                        "Rejected service provider registration: owner {MemberId} is not available to this user.",
                        serviceProviderViewModel.CommunityMemberId);

                    return new ValidationResponse(
                        "That community member could not be found. Choose an owner from your own council's residents, "
                        + "or leave the owner blank for a business this register does not hold a person for.");
                }

                Guid key = Guid.NewGuid();
                var actor = GetActor();
                var timestamp = DateTime.UtcNow;
                var contactId = Guid.NewGuid();

                var serviceProvider = new ServiceProviders()
                {
                    BusinessType = serviceProviderViewModel.BusinessType,
                    ServiceProviderType = serviceProviderViewModel.ServiceProviderType,

                    // The contact row is built here and its own identifier used for the foreign
                    // key. It used to take ContactDetailsId from the form as well, which is an
                    // empty Guid on a registration and a pointer at somebody else's contact row
                    // on a crafted post.
                    ContactDetailsId = contactId,
                    ContactPerson = serviceProviderViewModel.ContactPerson,
                    ContactDetails = new()
                    {
                        Id = contactId,
                        SecondaryCellphoneNumber = serviceProviderViewModel.SecondaryCellphoneNumber,
                        Email = serviceProviderViewModel.Email,
                        PrimaryCellphoneNumber = serviceProviderViewModel.PrimaryCellphoneNumber,
                    },
                    Id = key,
                    Name = name,
                    RegistrationNumber = serviceProviderViewModel.RegistrationNumber,
                    YearsOfExperience = serviceProviderViewModel.YearsOfExperience,
                    Description = serviceProviderViewModel.Description,
                    OperationalStatus = eServiceProviderOperationStatus.Submitted,
                    AdminRemark = serviceProviderViewModel.AdminRemark,
                    OperatingLicense = serviceProviderViewModel.OperatingLicense,

                    // Where it trades, and who runs it. The council is NOT set here and cannot
                    // be: SaveChanges derives it from the village.
                    VillageId = Normalise(serviceProviderViewModel.VillageId),
                    CommunityMemberId = Normalise(serviceProviderViewModel.CommunityMemberId),

                    CreatedBy = actor,
                    CreatedOn = timestamp,
                    ModifiedBy = actor,
                    ModifiedOn = timestamp,
                };

                serviceProviderViewModel.Id = key;

                // Through the service provider's own repository. This said _context.Project,
                // which worked only because the generic method resolves the set from its type
                // parameter - the same mistake ChiefService and WardService made.
                var results = await _context.ServiceProvider.CreateEntityAsync(serviceProvider);

                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to save the service provider";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the service provider");
                return new ValidationResponse("An error occurred while adding the service provider");
            }
        }

        /// <summary>
        /// Deactivates a service provider, keeping the record.
        /// </summary>
        /// <param name="serviceProviderViewModel">The view model naming the provider to deactivate.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <remarks>
        /// <para>
        /// It said "deletes" and did neither. It called the repository's
        /// <c>DeleteEntityAsync</c>, whose soft-delete branch is
        /// <c>//entity.IsActive = false;</c> — commented out — followed by an <c>Update</c> of an
        /// unchanged row and a save. So the screen reported "Service Provider Successfully
        /// Deleted", the provider stayed exactly where it was, and the next list showed it
        /// again. The same repository defect is recorded against five other services.
        /// </para>
        /// <para>
        /// Deactivating rather than deleting is also the right answer and not only the
        /// convenient one: a burial record points at its undertaker and a project at its
        /// subcontractor, so removing the row would take the history of work already done with
        /// it. This is the treatment requirement 47 settled on for a council.
        /// </para>
        /// </remarks>
        public async Task<ValidationResponse> DeleteServiceProviderAsync(ServiceProviderViewModel serviceProviderViewModel)
        {
            if (serviceProviderViewModel == null)
            {
                string errorMessage = string.Format("Input data is null");
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            if (serviceProviderViewModel.Id == Guid.Empty)
            {
                string errorMessage = "Invalid service provider ID";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                var serviceProvider = await _context.ServiceProvider.GetEntityAsync<ServiceProviders>(
                    sp => sp.Id == serviceProviderViewModel.Id, asNoTracking: false);

                if (serviceProvider == null)
                {
                    string errorMessage = "Service provider not found";
                    _logger.LogInformation("Deactivation refused: service provider not found or not visible.");
                    return new ValidationResponse(errorMessage);
                }

                if (!serviceProvider.IsActive)
                {
                    return new ValidationResponse("That service provider is already deactivated.");
                }

                serviceProvider.IsActive = false;
                serviceProvider.OperationalStatus = eServiceProviderOperationStatus.Suspended;
                serviceProvider.ModifiedBy = GetActor();
                serviceProvider.ModifiedOn = DateTime.UtcNow;

                var saveResult = await _context.SaveChangesAsync();

                if(!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to deactivate the service provider";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deactivating the service provider");
                return new ValidationResponse("An error occurred while deactivating the service provider");
            }
        }

        /// <summary>
        /// Asynchronously retrieves all service providers from the database.
        /// </summary>
        /// <returns>An <see cref="IEnumerable{ServiceProviderViewModel}"/> containing all service providers, or an empty collection if none are found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<IEnumerable<ServiceProviderViewModel>> GetAllServiceProvidersAsync()
        {
            try
            {
                // Village and CommunityMember are both optional navigations, so including
                // them left-joins and drops nothing. A shared provider - no village - still
                // appears on the register, which is the whole point of letting it have none.
                var serviceProviders = await _context.ServiceProvider.GetAllAsync<ServiceProviders>(
                    includes: "ContactDetails,Village,CommunityMember");

                if (serviceProviders == null || !serviceProviders.Any())
                {
                    _logger.LogInformation("No service providers found");
                    return Enumerable.Empty<ServiceProviderViewModel>();
                }

                return _mapper.Map<IEnumerable<ServiceProviderViewModel>>(serviceProviders);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving service providers");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a service provider by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the service provider to retrieve.</param>
        /// <returns>A <see cref="ServiceProviderViewModel"/> representing the service provider, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<ServiceProviderViewModel> GetServiceProviderByIdAsync(Guid id)
        {
            if (id == Guid.Empty)
            {
                string errorMessage = "Invalid service provider ID";
                _logger.LogError(errorMessage);
                return null;
            }

            try
            {
                // The detail screen showed no telephone number and no email, because this read
                // included nothing and the contact details live on their own row.
                var serviceProvider = await _context.ServiceProvider.GetEntityAsync<ServiceProviders>(
                    sp => sp.Id == id, includes: "ContactDetails,Village,CommunityMember");

                if (serviceProvider == null)
                {
                    _logger.LogInformation("Service provider not found for ID: {Id}", id);
                    return null;
                }

                return _mapper.Map<ServiceProviderViewModel>(serviceProvider);

            }catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the service provider");
                throw;
            }
        }

        /// <summary>
        /// Sets a provider's operational status, and changes nothing else.
        /// </summary>
        /// <param name="id">The provider whose status is being set.</param>
        /// <param name="status">The status to record.</param>
        /// <param name="cancellationToken">A token to cancel the operation.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating the result.</returns>
        /// <remarks>
        /// <para>
        /// The register's status dropdown posted <c>id</c> and <c>status</c> to the full edit
        /// action - a form post of one field to an action that takes a whole provider. It only
        /// ever worked because that action's mapper call was backwards and discarded the empty
        /// name, type, registration number and contact person it had been sent. Correcting
        /// the edit would have made the dropdown start blanking records, which is why this
        /// moved to a method of its own at the same time.
        /// </para>
        /// <para>
        /// Deactivating is deliberately not reachable from here. <see cref="eServiceProviderOperationStatus.Suspended"/>
        /// is a status a provider can be put into and out of; <c>IsActive</c> is whether the
        /// record is in use at all, and that belongs to <see cref="DeleteServiceProviderAsync"/>.
        /// </para>
        /// </remarks>
        public async Task<ValidationResponse> SetOperationalStatusAsync(
            Guid id,
            eServiceProviderOperationStatus status,
            CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return new ValidationResponse("Invalid service provider ID");
            }

            if (!Enum.IsDefined(typeof(eServiceProviderOperationStatus), status))
            {
                // A posted integer outside the enum binds without complaint and would be
                // written to the column, where it reads as a status no screen can name.
                return new ValidationResponse("That is not an operational status.");
            }

            try
            {
                var provider = await _context.ServiceProvider.GetEntityAsync<ServiceProviders>(
                    sp => sp.Id == id, asNoTracking: false, cancellationToken: cancellationToken);

                if (provider == null)
                {
                    _logger.LogInformation("Status change refused: service provider not found or not visible.");
                    return new ValidationResponse("Service provider not found");
                }

                if (provider.OperationalStatus == status)
                {
                    return new ValidationResponse();
                }

                provider.OperationalStatus = status;
                provider.ModifiedBy = GetActor();
                provider.ModifiedOn = DateTime.UtcNow;

                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }

                _logger.LogError("Failed to set the operational status of service provider {Id}.", id);
                return new ValidationResponse("Failed to update the operational status");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while setting the operational status");
                return new ValidationResponse("An error occurred while updating the operational status");
            }
        }

        /// <summary>
        /// Updates an existing service provider.
        /// </summary>
        /// <param name="serviceProviderViewModel">The view model containing the updated service provider details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <remarks>
        /// <para>
        /// <b>This changed nothing before, and said it had.</b> The line was
        /// <c>_mapper.Map(existingServiceProvider, serviceProviderViewModel)</c> — source first,
        /// destination second, so it copied the <i>stored entity onto the incoming view
        /// model</i> and threw the user's edits away. Only the operational status survived,
        /// because that was assigned to the entity before the map. Every other field a person
        /// typed — the name, the contact person, the registration number, the description —
        /// went nowhere, and the screen reported "Service Provider Successfully Updated".
        /// </para>
        /// <para>
        /// The fields are assigned by hand rather than by a corrected
        /// <c>Map(viewModel, entity)</c>. A map in that direction would also write
        /// <c>Id</c>, <c>CreatedBy</c>, <c>CreatedOn</c>, <c>ContactDetailsId</c> and the
        /// <c>Opportunities</c> collection from whatever the post happened to carry, which is
        /// the shape of defect already recorded against the death-report screen. What a form
        /// may change is listed here, and that list is the control.
        /// </para>
        /// </remarks>
        public async Task<ValidationResponse> UpdateServiceProviderAsync(ServiceProviderViewModel serviceProviderViewModel)
        {
            if (serviceProviderViewModel == null)
            {
                string errorMessage = "Input data is null";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            if (serviceProviderViewModel.Id == Guid.Empty)
            {
                string errorMessage = "Invalid service provider ID";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            if (string.IsNullOrWhiteSpace(serviceProviderViewModel.Name))
            {
                return new ValidationResponse("Service provider name is required");
            }

            try
            {
                // Tracked, because this is an edit and not a read.
                var existingServiceProvider = await _context.ServiceProvider.GetEntityAsync<ServiceProviders>(
                    sp => sp.Id == serviceProviderViewModel.Id, asNoTracking: false);

                if (existingServiceProvider == null)
                {
                    // Not found, or not this user's to edit - the council filter decides which,
                    // and the answer to both is the same one.
                    string errorMessage = "Service provider not found";
                    _logger.LogInformation("Update refused: service provider not found or not visible.");
                    return new ValidationResponse(errorMessage);
                }

                var name = serviceProviderViewModel.Name.Trim();

                var duplicate = await _context.ServiceProvider.DoesEntityExistAsync<ServiceProviders>(
                    sp => sp.Name == name && sp.IsActive && sp.Id != existingServiceProvider.Id);

                if (duplicate)
                {
                    return new ValidationResponse("A service provider with this name is already registered.");
                }

                if (!await MayUseVillageAsync(serviceProviderViewModel.VillageId))
                {
                    _logger.LogInformation(
                        "Update refused: village {VillageId} is not available to this user.",
                        serviceProviderViewModel.VillageId);

                    return new ValidationResponse(NoSuchVillage);
                }

                // Whether the provider is shared is a different question from which village it
                // is in, and a confined user may not answer it. Said here so the person reads
                // the rule; enforced at the save by RefuseCouncilEscape, which is the guard
                // that holds whatever any service forgets.
                if (_council.IsCouncilScoped
                    && (Normalise(serviceProviderViewModel.VillageId) == null)
                        != (existingServiceProvider.VillageId == null))
                {
                    _logger.LogInformation(
                        "Update refused: a confined user cannot change whether provider {Id} is shared.",
                        existingServiceProvider.Id);

                    return new ValidationResponse(CannotChangeSharing);
                }

                var owner = Normalise(serviceProviderViewModel.CommunityMemberId);

                if (owner != null
                    && owner != existingServiceProvider.CommunityMemberId
                    && !await _context.CommunityMembers.DoesEntityExistAsync<CommunityMember>(
                        c => c.Id == owner.Value))
                {
                    return new ValidationResponse(
                        "That community member could not be found. Choose an owner from your own council's residents, "
                        + "or leave the owner blank for a business this register does not hold a person for.");
                }

                existingServiceProvider.Name = name;
                existingServiceProvider.Description = serviceProviderViewModel.Description;
                existingServiceProvider.ContactPerson = serviceProviderViewModel.ContactPerson;
                existingServiceProvider.ServiceProviderType = serviceProviderViewModel.ServiceProviderType;
                existingServiceProvider.BusinessType = serviceProviderViewModel.BusinessType;
                existingServiceProvider.RegistrationNumber = serviceProviderViewModel.RegistrationNumber;
                existingServiceProvider.YearsOfExperience = serviceProviderViewModel.YearsOfExperience;
                existingServiceProvider.OperationalStatus = serviceProviderViewModel.OperationalStatus;
                existingServiceProvider.AdminRemark = serviceProviderViewModel.AdminRemark;

                // Moving a provider is how its council changes: SaveChanges re-derives the
                // council from the village, and clears it when the village is cleared.
                existingServiceProvider.VillageId = Normalise(serviceProviderViewModel.VillageId);
                existingServiceProvider.CommunityMemberId = owner;

                // A permit is only replaced when a new one was uploaded. Assigning it
                // unconditionally would wipe the stored file name on every edit of a name.
                if (!string.IsNullOrWhiteSpace(serviceProviderViewModel.OperatingLicense))
                {
                    existingServiceProvider.OperatingLicense = serviceProviderViewModel.OperatingLicense;
                }

                existingServiceProvider.ModifiedBy = GetActor();
                existingServiceProvider.ModifiedOn = DateTime.UtcNow;

                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }

                string saveFailed = "Failed to update the service provider";
                _logger.LogError(saveFailed);
                return new ValidationResponse(saveFailed);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the service provider");
                return new ValidationResponse("An error occurred while updating the service provider");
            }
        }

        /// <summary>
        /// Asynchronously retrieves a collection of service providers formatted for selection controls.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="SelectViewModel"/> instances.
        /// </returns>
        public async Task<IEnumerable<SelectViewModel>> GetServiceProvidersForSelectAsync(CancellationToken cancellationToken = default)
        {
            return await _context.ServiceProvider.GetAllByAsync<ServiceProviders, SelectViewModel>(
                  selector: sp => new SelectViewModel
                  {
                      Id = sp.Id,
                      DisplayText = $"({sp.RegistrationNumber}) {sp.Name}"
                  });
        }

    }
}
