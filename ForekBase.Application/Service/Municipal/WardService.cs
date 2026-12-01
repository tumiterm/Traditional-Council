// <copyright file="WardService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    30/05/2025 12:51 PM
// Purpose:         Defines the WardService implementation

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using Microsoft.EntityFrameworkCore;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Village;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Municipal
{
    /// <summary>
    /// Service responsible for managing ward operations.
    /// </summary>
    public class WardService : IWardService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<WardService> _logger;
        private readonly IMapper _mapper;
        private readonly ICurrentUserContext _currentUser;

        /// <summary>Recorded as the actor when no user is signed in.</summary>
        private const string SystemActor = "System";
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="WardService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        /// <param name="currentUser">The signed-in user, for the audit columns.</param>
        public WardService(IUnitOfWork context, ILogger<WardService> logger, IMapper mapper, ICurrentUserContext currentUser)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper;
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        /// <summary>
        /// Asynchronously adds a new ward to the database.
        /// </summary>
        /// <param name="wardViewModel">The view model containing the ward details to add.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> AddWardAsync(WardViewModel wardViewModel, CancellationToken cancellationToken = default)
        {
            if (wardViewModel == null)
            {
                return new ValidationResponse("Input data is null");
            }

            if (wardViewModel.MunicipalityId == Guid.Empty)
            {
                return new ValidationResponse("A municipality must be selected.");
            }

            if (wardViewModel.Number <= 0)
            {
                return new ValidationResponse("A ward number is required.");
            }

            var municipalityExists = await _context.Municipality.DoesEntityExistAsync<Municipality>(
                m => m.Id == wardViewModel.MunicipalityId, cancellationToken);

            if (!municipalityExists)
            {
                return new ValidationResponse("That municipality could not be found.");
            }

            // The number identifies a ward within its municipality, and is uniquely indexed.
            // The check used to be on Description instead, so one municipality could hold two
            // wards numbered 5 while being refused two called "Ward 5".
            var exists = await _context.Ward.DoesEntityExistAsync<Ward>(
                w => w.Number == wardViewModel.Number && w.MunicipalityId == wardViewModel.MunicipalityId,
                cancellationToken);

            if (exists)
            {
                return new ValidationResponse($"Ward {wardViewModel.Number} already exists in that municipality.");
            }

            try
            {
                var actor = GetActor();

                var ward = new Ward
                {
                    Id = Guid.NewGuid(),
                    Description = Trimmed(wardViewModel.Description),
                    Number = wardViewModel.Number,
                    MunicipalityId = wardViewModel.MunicipalityId,

                    // Municipality is NOT assigned from the view model. It used to be, which
                    // let a posted form carry an entity graph into a table every council in
                    // the system shares. The foreign key above is the whole relationship.
                    CreatedBy = actor,
                    ModifiedBy = actor,
                    IsActive = true,
                };

                var result = await _context.Ward.CreateEntityAsync(ward, cancellationToken: cancellationToken);

                if (result == null)
                {
                    return new ValidationResponse("Something went wrong while creating the ward");
                }

                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Ward {Number} added to municipality {MunicipalityId} by {Actor}.",
                    ward.Number,
                    ward.MunicipalityId,
                    actor);

                return new ValidationResponse();
            }
            catch (DbUpdateException ex)
            {
                _logger.LogWarning(ex, "Ward {Number} was refused by the database.", wardViewModel.Number);
                return new ValidationResponse(
                    $"Ward {wardViewModel.Number} could not be saved - that number is already used in this municipality.");
            }
            catch (Exception ex)
            {
                // Was `throw new Exception(ex.Message)`, which discarded the type and the
                // stack and bypassed the controller's error handling entirely.
                _logger.LogError(ex, "Failed to add ward {Number}.", wardViewModel.Number);
                return new ValidationResponse("An unexpected error occurred while adding the ward.");
            }
        }

        /// <summary>
        /// Asynchronously retrieves wards providers from the database.
        /// </summary>
        /// <returns>An <see cref="IEnumerable{WardViewModel}"/> containing all wards, or an empty collection if none are found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<IEnumerable<WardViewModel>> GetAllWardsAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
        {
            var list = await _context.Ward.GetAllAsync<Ward>(
                filter: includeInactive ? null : w => w.IsActive,
                sort: q => q.OrderBy(w => w.Municipality.Name).ThenBy(w => w.Number),
                includes: "Municipality",
                cancellationToken: cancellationToken);

            if (list == null || !list.Any())
            {
                return Enumerable.Empty<WardViewModel>();
            }

            return list.Select(ToViewModel).ToList();
        }

        /// <summary>
        /// Asynchronously retrieves a ward by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the ward to retrieve.</param>
        /// <returns>A <see cref="WardViewModel"/> representing the ward, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        /// <remarks>
        /// Returns null for a ward that is not there. It used to guard an empty id and a
        /// missing row with <c>Guard</c>, both of which throw - so asking for a ward that had
        /// been removed produced a 500 rather than a not-found.
        /// </remarks>
        public async Task<WardViewModel> GetWardByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return null;
            }

            try
            {
                var ward = await _context.Ward.GetEntityAsync<Ward>(
                    w => w.Id == id, includes: "Municipality", cancellationToken: cancellationToken);

                return ward == null ? null : ToViewModel(ward);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the ward");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a ward by the municipality unique identifier.
        /// </summary>
        /// <param name="municipalityId">The unique identifier of the municipality.</param>
        /// <returns>A <see cref="WardViewModel"/> representing the ward, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        /// <remarks>
        /// An empty municipality id returns nothing rather than throwing. This feeds the
        /// ward dropdowns on the plot and cultural-event screens, which call it whenever the
        /// municipality select changes - including when it is cleared.
        /// </remarks>
        public async Task<IEnumerable<WardViewModel>> GetWardsByMunicipality(Guid municipalityId, CancellationToken cancellationToken = default)
        {
            if (municipalityId == Guid.Empty)
            {
                return Enumerable.Empty<WardViewModel>();
            }

            var list = await _context.Ward.GetAllAsync<Ward>(
                filter: w => w.MunicipalityId == municipalityId && w.IsActive,
                sort: q => q.OrderBy(w => w.Number),
                cancellationToken: cancellationToken);

            if (list == null || !list.Any())
            {
                return Enumerable.Empty<WardViewModel>();
            }

            return list.Select(ToViewModel).ToList();
        }

        /// <summary>
        /// Asynchronously retrieves a collection of wards formatted for selection controls,
        /// including their associated municipality names.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="SelectViewModel"/> instances.
        /// </returns>
        /// <remarks>
        /// The token was accepted and then not passed on, so cancelling the request did not
        /// cancel the query. The ward number is in the label now: "Ward 5" alone is ambiguous
        /// across municipalities, and the description is optional.
        /// </remarks>
        public async Task<IEnumerable<SelectViewModel>> GetWardsForSelectAsync(CancellationToken cancellationToken = default)
        {
            return await _context.Ward.GetAllByAsync<Ward, SelectViewModel>(
                filter: w => w.IsActive,
                includes: "Municipality",
                cancellationToken: cancellationToken,
                selector: w => new SelectViewModel
                {
                    Id = w.Id,
                    DisplayText = w.Description == null
                        ? $"Ward {w.Number} ({w.Municipality.Name})"
                        : $"Ward {w.Number} - {w.Description} ({w.Municipality.Name})",
                });
        }

        /// <summary>
        /// Projects a ward onto its view model, without exposing the municipality entity.
        /// </summary>
        private static WardViewModel ToViewModel(Ward ward) => new()
        {
            Id = ward.Id,
            Number = ward.Number,
            Description = ward.Description,
            MunicipalityId = ward.MunicipalityId,
            MunicipalityName = ward.Municipality?.Name,
            IsActive = ward.IsActive,
        };

        /// <summary>
        /// Asynchronously updates an existing ward in the database.
        /// </summary>
        /// <param name="wardViewModel">The view model containing the updated ward details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        /// <remarks>
        /// This could not work. It loaded an <c>ICollection&lt;Ward&gt;</c> with
        /// <c>GetAllAsync</c> and then mapped a <c>WardViewModel</c> onto the collection,
        /// which AutoMapper has no map for; the guard above it tested that collection for
        /// null, which an empty collection is not, so a ward that did not exist passed
        /// straight through; and it saved through <c>_context.ServiceProvider</c> - the
        /// service provider repository, not the ward one. Every call ended in the catch and
        /// returned "An error occurred while updating the ward".
        /// </remarks>
        public async Task<ValidationResponse> UpdateWardAsync(WardViewModel wardViewModel, CancellationToken cancellationToken = default)
        {
            if (wardViewModel == null)
            {
                return new ValidationResponse("Input data is null");
            }

            if (wardViewModel.Id == Guid.Empty)
            {
                return new ValidationResponse("No ward was identified.");
            }

            if (wardViewModel.Number <= 0)
            {
                return new ValidationResponse("A ward number is required.");
            }

            try
            {
                var ward = await _context.Ward.GetEntityAsync<Ward>(
                    w => w.Id == wardViewModel.Id, asNoTracking: false, cancellationToken: cancellationToken);

                if (ward == null)
                {
                    return new ValidationResponse("Ward not found.");
                }

                if (ward.Number != wardViewModel.Number
                    && await _context.Ward.DoesEntityExistAsync<Ward>(
                        w => w.Number == wardViewModel.Number
                             && w.MunicipalityId == ward.MunicipalityId
                             && w.Id != ward.Id,
                        cancellationToken))
                {
                    return new ValidationResponse($"Ward {wardViewModel.Number} already exists in that municipality.");
                }

                // The number and description are the editable facts. The municipality is not:
                // moving a ward between municipalities is a boundary redetermination, not an
                // edit, and the ward number's uniqueness is scoped to the municipality it is
                // already in.
                ward.Number = wardViewModel.Number;
                ward.Description = Trimmed(wardViewModel.Description);
                ward.ModifiedBy = GetActor();
                ward.ModifiedOn = DateTime.UtcNow;

                await _context.Ward.UpdateEntityAsync(ward, cancellationToken: cancellationToken);

                _logger.LogInformation("Updated ward {WardId}.", ward.Id);

                return new ValidationResponse();
            }
            catch (DbUpdateException ex)
            {
                _logger.LogWarning(ex, "Ward {WardId} was refused by the database on update.", wardViewModel.Id);
                return new ValidationResponse(
                    $"Ward {wardViewModel.Number} could not be saved - that number is already used in this municipality.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the ward");
                return new ValidationResponse("An error occurred while updating the ward");
            }
        }

        /// <summary>
        /// Takes a ward out of use, keeping the record.
        /// </summary>
        /// <param name="id">The ward's unique identifier.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating the result.</returns>
        /// <remarks>
        /// There was no way to retire a ward at all. Wards are referenced by plots and
        /// cultural events, so the row stays and the flag changes.
        /// </remarks>
        public async Task<ValidationResponse> DeactivateWardAsync(Guid id, CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return new ValidationResponse("No ward was identified.");
            }

            try
            {
                var ward = await _context.Ward.GetEntityAsync<Ward>(
                    w => w.Id == id, asNoTracking: false, cancellationToken: cancellationToken);

                if (ward == null)
                {
                    return new ValidationResponse("Ward not found.");
                }

                if (!ward.IsActive)
                {
                    return new ValidationResponse("That ward is already inactive.");
                }

                ward.IsActive = false;
                ward.ModifiedBy = GetActor();
                ward.ModifiedOn = DateTime.UtcNow;

                await _context.SaveChangesAsync(cancellationToken);

                return new ValidationResponse { Message = "Ward deactivated." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to deactivate ward {WardId}.", id);
                return new ValidationResponse("An unexpected error occurred while deactivating the ward.");
            }
        }

        #region Private Helpers

        /// <summary>Returns the acting user for the audit columns, or the system actor.</summary>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        /// <summary>Returns <paramref name="value"/> trimmed, or null when it holds nothing.</summary>
        private static string? Trimmed(string? value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        #endregion
    }
}
