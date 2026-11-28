// <copyright file="PlotOccupantService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    23/06/2025 12:29 PM
// Purpose:         Defines the PlotOccupantService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.Community;
using ForekBase.Application.Service.VillagePlot;
using ForekBase.Application.Service.VillagePlotTransaction;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.VillagePlotOccupant
{
    public class PlotOccupantService : IPlotOccupantService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<PlotOccupantService> _logger;
        private readonly IPlotService _plotService;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="PlotOccupantService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public PlotOccupantService(IUnitOfWork context, ILogger<PlotOccupantService> logger,IMapper mapper, IPlotService plotService)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _plotService = plotService ?? throw new ArgumentNullException(nameof(plotService));
        }

        /// <summary>
        /// Asynchronously adds a new plot occupant with associated history and transaction records.
        /// </summary>
        /// <param name="plotOccupantViewModel">The view model containing plot occupant details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating the operation's success or failure.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="plotOccupantViewModel"/> is null.</exception>
        public async Task<ValidationResponse> AddPlotOccupantAsync(PlotOccupantViewModel plotOccupantViewModel)
        {
            Guard.AgainstNull(plotOccupantViewModel, nameof(plotOccupantViewModel));

            try
            {
                bool exists = await _context.PlotOccupants.DoesEntityExistAsync<PlotOccupant>(po => po.CommunityMemberId == plotOccupantViewModel.CommunityMemberId && po.PlotId == plotOccupantViewModel.PlotId);

                if (exists)
                {
                    const string errorMessage = "Plot occupant already registered for this plot.";
                    _logger.LogWarning("Attempted to add duplicate plot occupant for CommunityMemberId: {CommunityMemberId}, PlotId: {PlotId}",plotOccupantViewModel.CommunityMemberId, plotOccupantViewModel.PlotId);
                    return new ValidationResponse(errorMessage);
                }

                Guard.AgainstInvalidEnum(plotOccupantViewModel.Role, nameof(plotOccupantViewModel.Role));

                if(plotOccupantViewModel.Role == ePlotOccupantRole.Inherited)
                {
                    //not yet supported as i dont have a clear workaround this
                    return new ValidationResponse("Functionality for 'Inheritance' not yet supported.");
                }

                var auditModel = await CreateAuditTrailModel(plotOccupantViewModel);

                var plotOccupant = _mapper.Map<PlotOccupant>(plotOccupantViewModel);
                var plotHistory = _mapper.Map<PlotHistory>(auditModel.PlotHistoryViewModel);
                var plotTransaction = _mapper.Map<PlotTransaction>(auditModel.PlotTransactionViewModel);

                var createdEntities = new List<object>();

                try
                {
                    var occupantResult = await _context.PlotOccupants.CreateEntityAsync(plotOccupant);
                    createdEntities.Add(plotOccupant);

                    var historyResult = await _context.PlotHistory.CreateEntityAsync(plotHistory);
                    createdEntities.Add(plotHistory);

                    var transactionResult = await _context.PlotTransaction.CreateEntityAsync(plotTransaction);
                    createdEntities.Add(plotTransaction);

                    var plot = await _plotService.GetPlotByIdAsync(plotOccupantViewModel.PlotId);

                    var saveResult = await _context.SaveChangesAsync();

                    if (saveResult.IsError)
                    {
                        await RollbackChangesAsync(createdEntities);
                        string errorMessage = "Failed to persist plot occupant data.";
                        _logger.LogError("Failed to save plot occupant data: {Error}", saveResult.ErrorDescription);
                        return new ValidationResponse(errorMessage);
                    }

                    _logger.LogInformation("Successfully added plot occupant for CommunityMemberId: {CommunityMemberId}, PlotId: {PlotId}",plotOccupantViewModel.CommunityMemberId, plotOccupantViewModel.PlotId);

                    plot.Status = ePlotStatus.Assigned;
                    plot.CommunityMemberId = plotOccupantViewModel.CommunityMemberId;
                    await _plotService.UpdatePlotAsync(plot);

                    //await _communityMembersService.UpdateCommunityMemberAsync(member);
                    return new ValidationResponse();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error during plot occupant creation for CommunityMemberId: {CommunityMemberId}, PlotId: {PlotId}",plotOccupantViewModel.CommunityMemberId, plotOccupantViewModel.PlotId);
                    await RollbackChangesAsync(createdEntities);
                    return new ValidationResponse("Failed to create plot occupant due to an internal error.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while processing plot occupant addition for CommunityMemberId: {CommunityMemberId}",plotOccupantViewModel.CommunityMemberId);
                return new ValidationResponse("An unexpected error occurred while processing the request.");
            }
        }

        public async Task<ValidationResponse> DeletePlotOccupantAsync(PlotOccupantViewModel plotOccupantViewModel)
        {
            Guard.AgainstNull(plotOccupantViewModel, nameof(plotOccupantViewModel));

            Guard.AgainstEmptyGuid(plotOccupantViewModel.Id, nameof(plotOccupantViewModel.Id));

            try
            {
                var plot = await _context.PlotOccupants.GetEntityAsync<PlotOccupant>(p => p.Id == plotOccupantViewModel.Id);

                if (plot == null)
                {
                    string errorMessage = "PlotOccupant not found";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

                await _context.PlotOccupants.DeleteEntityAsync(plot);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to delete the PlotOccupant";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting the PlotOccupant");
                return new ValidationResponse("An error occurred while deleting the PlotOccupant");
            }
        }

        public async Task<IEnumerable<PlotOccupantViewModel>> GetAllPlotOccupantsAsync()
        {
            try
            {
                var plots = await _context.PlotOccupants.GetAllAsync<PlotOccupant>(includes: "Plot.Ward,CommunityMember");

                if (plots == null || !plots.Any())
                {
                    _logger.LogInformation("No plot-occupants found");
                    return Enumerable.Empty<PlotOccupantViewModel>();
                }

                return _mapper.Map<IEnumerable<PlotOccupantViewModel>>(plots);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving plots...");
                throw;
            }
        }

        public async Task<PlotOccupantViewModel> GetPlotOccupantByIdAsync(Guid Id)
        {
            Guard.AgainstEmptyGuid(Id, nameof(Id));

            try
            {
                var plot = await _context.PlotOccupants.GetEntityAsync<PlotOccupant>(p => p.Id == Id);

                Guard.AgainstNull(plot, nameof(plot));

                return _mapper.Map<PlotOccupantViewModel>(plot);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the plot-occupants");
                throw;
            }
        }

        public async Task<ValidationResponse> UpdatePlotOccupantAsync(PlotOccupantViewModel plotOccupantViewModel)
        {
            Guard.AgainstNull(plotOccupantViewModel, nameof(plotOccupantViewModel));

            Guard.AgainstEmptyGuid(plotOccupantViewModel.Id, nameof(plotOccupantViewModel.Id));

            try
            {
                var existingPlotOccupant = await _context.PlotOccupants.GetEntityAsync<PlotOccupant>(p => p.Id == plotOccupantViewModel.Id);

                Guard.AgainstNull(plotOccupantViewModel, nameof(existingPlotOccupant));

                _mapper.Map(plotOccupantViewModel, existingPlotOccupant);
                await _context.PlotOccupants.UpdateEntityAsync(existingPlotOccupant);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to update the PlotOccupant";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the PlotOccupant");
                return new ValidationResponse("An error occurred while updating the PlotOccupant");
            }
        }

        #region Usings

        /// <summary>
        /// Creates an audit trail model for plot occupant operations.
        /// </summary>
        /// <param name="plotOccupantViewModel">The plot occupant view model.</param>
        /// <returns>A <see cref="PlotOccupantAuditTrailViewModel"/> containing history and transaction data.</returns>
        private async Task<PlotOccupantAuditTrailViewModel> CreateAuditTrailModel(PlotOccupantViewModel plotOccupantViewModel)
        {
            var plot = await _plotService.GetPlotByIdAsync(plotOccupantViewModel.PlotId);   

            return new PlotOccupantAuditTrailViewModel
            {
                PlotOccupantViewModel = plotOccupantViewModel,
                PlotHistoryViewModel = new PlotHistoryViewModel
                {
                    ChangeReason = "Initial assignment",
                    OwnerId = plotOccupantViewModel.CommunityMemberId,
                    Owner = plotOccupantViewModel.CommunityMember,
                    PlotId = plotOccupantViewModel.PlotId,
                    Plot = plotOccupantViewModel.Plot,
                    Size = plot?.Size ?? throw new ArgumentException("Plot size is required"),
                    Status = plot?.Status ?? throw new ArgumentException("Plot status is required"),
                    Timestamp = DateTime.UtcNow,
                    WardId = plot?.WardId ?? throw new ArgumentException("Ward ID is required"),
                    Type = plot?.Type ?? throw new ArgumentException("Plot type is required"),
                    Id = Guid.NewGuid(),
                    VillageId = plot.VillageId
                },
                PlotTransactionViewModel = new PlotTransactionViewModel
                {
                    Amount = 0,
                    FromOwnerId = null,
                    FromOwner = plotOccupantViewModel.CommunityMember,
                    Notes = "Initial plot assignment",
                    PlotId = plotOccupantViewModel.PlotId,
                    Plot = plotOccupantViewModel.Plot,
                    TransactionDate = DateTime.UtcNow,
                    Type = ePlotTransactionType.Assignment,
                    ToOwnerId = plotOccupantViewModel.CommunityMemberId,
                    Id = Guid.NewGuid(),
                }
            };
        }

        /// <summary>
        /// Attempts to rollback created entities in case of a failure.
        /// </summary>
        /// <param name="createdEntities">List of entities that were created.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        private async Task RollbackChangesAsync(List<object> createdEntities)
        {
            foreach (var entity in createdEntities)
            {
                try
                {
                    switch (entity)
                    {
                        case PlotOccupant occupant:
                            await _context.PlotOccupants.DeleteEntityAsync(occupant);
                            break;
                        case PlotHistory history:
                            await _context.PlotHistory.DeleteEntityAsync(history);
                            break;
                        case PlotTransaction transaction:
                            await _context.PlotTransaction.DeleteEntityAsync(transaction);
                            break;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to rollback entity of type {EntityType}", entity.GetType().Name);
                }
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save rollback changes");
            }
        }

        #endregion
    }
}

