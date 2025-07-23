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
using ForekBase.Application.Service.VillagePlot;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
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
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="PlotOccupantService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public PlotOccupantService(IUnitOfWork context, ILogger<PlotOccupantService> logger,IMapper mapper)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper;
        }

        public async Task<ValidationResponse> AddPlotOccupantAsync(PlotOccupantViewModel plotOccupantViewModel)
        {
            Guard.AgainstNull(plotOccupantViewModel, nameof(plotOccupantViewModel));

            var exists = await _context.PlotOccupants.DoesEntityExistAsync<PlotOccupant>(po => po.CommunityMemberId == plotOccupantViewModel.CommunityMemberId && po.PlotId == plotOccupantViewModel.Id);

            if (exists)
            {
                const string errorMessage = "This PlotOccupant is already registered and existing.";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                var plot = _mapper.Map<PlotOccupant>(plotOccupantViewModel);

                var results = await _context.PlotOccupants.CreateEntityAsync(plot);

                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to save the PlotOccupant";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the PlotOccupant.");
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
                var plots = await _context.PlotOccupants.GetAllAsync<PlotOccupant>();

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
                var existingPlotOccupant = await _context.PlotOccupants.GetEntityAsync<PlotOccupant>(p => p.Id == p.Id);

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
    }
}
