// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CouncilMunicipalWardService implementation

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.EntityFrameworkCore;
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
    /// Manages which municipal electoral wards a traditional council's communities fall
    /// within.
    /// </summary>
    /// <remarks>
    /// Small and separate on purpose. It is one relationship with one job - deciding which of
    /// the shared councillor records this council can see - and putting it on the already
    /// large traditional council service would bury it.
    /// </remarks>
    public class CouncilMunicipalWardService : ICouncilMunicipalWardService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<CouncilMunicipalWardService> _logger;
        private readonly ICurrentUserContext _currentUser;

        /// <summary>Recorded as the actor when no user is signed in.</summary>
        private const string SystemActor = "System";
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CouncilMunicipalWardService"/> class.
        /// </summary>
        /// <param name="context">The unit of work.</param>
        /// <param name="logger">The logger.</param>
        /// <param name="currentUser">The signed-in user, for the audit columns.</param>
        public CouncilMunicipalWardService(IUnitOfWork context, ILogger<CouncilMunicipalWardService> logger, ICurrentUserContext currentUser)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> DeclareAsync(Guid traditionalCouncilId, Guid wardId, string notes = null, CancellationToken cancellationToken = default)
        {
            if (traditionalCouncilId == Guid.Empty)
            {
                return new ValidationResponse("A traditional council must be selected.");
            }

            if (wardId == Guid.Empty)
            {
                return new ValidationResponse("A municipal ward must be selected.");
            }

            try
            {
                var council = await _context.TraditionalCouncil.GetEntityAsync<Domain.Entities.TraditionalCouncil>(
                    c => c.Id == traditionalCouncilId, cancellationToken: cancellationToken);

                if (council == null)
                {
                    return new ValidationResponse("That traditional council could not be found.");
                }

                var ward = await _context.Ward.GetEntityAsync<Ward>(
                    w => w.Id == wardId, includes: "Municipality", cancellationToken: cancellationToken);

                if (ward == null)
                {
                    return new ValidationResponse("That municipal ward could not be found.");
                }

                // Two councils may both declare the same ward - that is the point, since a
                // ward councillor can represent communities under several councils. What is
                // refused is the same council declaring it twice.
                var already = await _context.TraditionalCouncilMunicipalWard
                    .DoesEntityExistAsync<TraditionalCouncilMunicipalWard>(
                        x => x.TraditionalCouncilId == traditionalCouncilId && x.WardId == wardId,
                        cancellationToken);

                if (already)
                {
                    return new ValidationResponse($"Ward {ward.Number} is already declared for {council.Name}.");
                }

                var actor = GetActor();

                await _context.TraditionalCouncilMunicipalWard.CreateEntityAsync(
                    new TraditionalCouncilMunicipalWard
                    {
                        Id = Guid.NewGuid(),
                        TraditionalCouncilId = traditionalCouncilId,
                        WardId = wardId,
                        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
                        Name = $"Ward {ward.Number}",
                        CreatedBy = actor,
                        ModifiedBy = actor,
                    },
                    cancellationToken: cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Ward {Number} declared for council {Council} by {Actor}.", ward.Number, council.Name, actor);

                return new ValidationResponse();
            }
            catch (DbUpdateException ex)
            {
                _logger.LogWarning(ex, "Declaring ward {WardId} was refused by the database.", wardId);
                return new ValidationResponse("That ward could not be declared - it may already be on the list.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to declare ward {WardId}.", wardId);
                return new ValidationResponse("An unexpected error occurred while declaring the ward.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> WithdrawAsync(Guid id, CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return new ValidationResponse("No declared ward was identified.");
            }

            try
            {
                var declared = await _context.TraditionalCouncilMunicipalWard
                    .GetEntityAsync<TraditionalCouncilMunicipalWard>(
                        x => x.Id == id, asNoTracking: false, cancellationToken: cancellationToken);

                if (declared == null)
                {
                    return new ValidationResponse("That declared ward could not be found.");
                }

                if (!declared.IsActive)
                {
                    return new ValidationResponse("That ward has already been withdrawn.");
                }

                declared.IsActive = false;
                declared.ModifiedBy = GetActor();
                declared.ModifiedOn = DateTime.UtcNow;

                await _context.SaveChangesAsync(cancellationToken);

                return new ValidationResponse { Message = "Ward withdrawn." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to withdraw declared ward {Id}.", id);
                return new ValidationResponse("An unexpected error occurred while withdrawing the ward.");
            }
        }

        /// <inheritdoc />
        public async Task<IEnumerable<CouncilMunicipalWardViewModel>> GetDeclaredWardsAsync(CancellationToken cancellationToken = default)
        {
            // Tenant-scoped, so this returns only this council's declarations.
            var declared = await _context.TraditionalCouncilMunicipalWard
                .GetAllAsync<TraditionalCouncilMunicipalWard>(
                    filter: x => x.IsActive,
                    includes: "Ward,Ward.Municipality,TraditionalCouncil",
                    cancellationToken: cancellationToken);

            if (declared == null || declared.Count == 0)
            {
                return Enumerable.Empty<CouncilMunicipalWardViewModel>();
            }

            var wardIds = declared.Select(d => d.WardId).Distinct().ToList();

            // One query for the councillor counts rather than one per ward.
            var assignments = await _context.CouncillorWard.GetAllAsync<CouncillorWard>(
                filter: a => wardIds.Contains(a.WardId) && a.EndedOn == null && a.IsActive,
                cancellationToken: cancellationToken);

            var counts = assignments
                .GroupBy(a => a.WardId)
                .ToDictionary(g => g.Key, g => g.Count());

            return declared
                .Select(d => new CouncilMunicipalWardViewModel
                {
                    Id = d.Id,
                    WardId = d.WardId,
                    WardNumber = d.Ward?.Number ?? 0,
                    WardDescription = d.Ward?.Description,
                    MunicipalityName = d.Ward?.Municipality?.Name,
                    TraditionalCouncilName = d.TraditionalCouncil?.Name,
                    Notes = d.Notes,
                    CurrentCouncillors = counts.TryGetValue(d.WardId, out var n) ? n : 0,
                })
                .OrderBy(d => d.MunicipalityName)
                .ThenBy(d => d.WardNumber)
                .ToList();
        }

        /// <summary>Returns the acting user for the audit columns, or the system actor.</summary>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }
    }
}
