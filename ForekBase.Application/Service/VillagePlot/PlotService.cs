// <copyright file="PlotService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    23/06/2025 12:04 PM
// Purpose:         Defines the PlotService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.Community;
using ForekBase.Application.Service.Finance;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Finance;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.VillagePlot
{
    /// <summary>
    /// Service responsible for managing Plot operations.
    /// </summary>
    public class PlotService : IPlotService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<PlotService> _logger;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="PlotService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public PlotService(IUnitOfWork context, ILogger<PlotService> logger, IMapper mapper)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper;
        }
      
        public async Task<ValidationResponse> AddPlotAsync(PlotViewModel plotViewModel)
        {
            Guard.AgainstNull(plotViewModel, nameof(plotViewModel));

            var exists = await _context.Plot.DoesEntityExistAsync<Plot>(p => p.PlotNumber == plotViewModel.PlotNumber);

            if (exists)
            {
                const string errorMessage = "This Plot is already registered and existing.";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                var levy = _mapper.Map<Plot>(plotViewModel);

                var results = await _context.Plot.CreateEntityAsync(levy);

                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to save the Plot";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the Plot.");
                return new ValidationResponse("An unexpected error occurred while processing the request.");
            }
        }

        public async Task<ValidationResponse> DeletePlotAsync(PlotViewModel plotViewModel)
        {
            Guard.AgainstNull(plotViewModel, nameof(plotViewModel));

            Guard.AgainstEmptyGuid(plotViewModel.Id, nameof(plotViewModel.Id));

            try
            {
                var plot = await _context.Plot.GetEntityAsync<Plot>(p => p.Id == plotViewModel.Id);

                if (plot == null)
                {
                    string errorMessage = "Plot not found";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

                await _context.Plot.DeleteEntityAsync(plot);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to delete the Plot";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting the Plot");
                return new ValidationResponse("An error occurred while deleting the Plot");
            }
        }

        public async Task<IEnumerable<PlotViewModel>> GetAllPlotsAsync()
        {
            try
            {
                var plots = await _context.Plot.GetAllAsync<Plot>();

                if (plots == null || !plots.Any())
                {
                    _logger.LogInformation("No plots found");
                    return Enumerable.Empty<PlotViewModel>();
                }

                return _mapper.Map<IEnumerable<PlotViewModel>>(plots);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving plots...");
                throw;
            }
        }

        public async Task<PlotViewModel> GetPlotByIdAsync(Guid Id)
        {
            Guard.AgainstEmptyGuid(Id, nameof(Id));

            try
            {
                var plot = await _context.Plot.GetEntityAsync<Plot>(p => p.Id == Id);

                Guard.AgainstNull(plot, nameof(plot));

                return _mapper.Map<PlotViewModel>(plot);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the plot");
                throw;
            }
        }

        public async Task<ValidationResponse> UpdatePlotAsync(PlotViewModel plotViewModel)
        {
            Guard.AgainstNull(plotViewModel, nameof(plotViewModel));

            Guard.AgainstEmptyGuid(plotViewModel.Id, nameof(plotViewModel.Id));

            try
            {
                var existingPlot = await _context.Plot.GetEntityAsync<Plot>(p => p.Id == p.Id);

                Guard.AgainstNull(plotViewModel, nameof(existingPlot));

                _mapper.Map(plotViewModel, existingPlot);
                await _context.Plot.UpdateEntityAsync(existingPlot);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to update the Plot";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the Plot");
                return new ValidationResponse("An error occurred while updating the Plot");
            }
        }
    }
}
