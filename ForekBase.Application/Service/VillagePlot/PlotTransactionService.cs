// <copyright file="PlotTransactionService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    24/06/2025 01:20 AM
// Purpose:         Defines the PlotTransactionService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.VillagePlotTransaction;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.VillagePlot
{
    /// <summary>
    /// Service responsible for managing the plot-transactions operations.
    /// </summary>
    public class PlotTransactionService : IPlotTransactionService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<PlotTransactionService> _logger;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="PlotTransactionService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public PlotTransactionService(IUnitOfWork context, ILogger<PlotTransactionService> logger, IMapper mapper)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper;
        }

        public async Task<ValidationResponse> AddPlotTransactionAsync(PlotTransactionViewModel plotTransactionViewModel)
        {
            Guard.AgainstNull(plotTransactionViewModel, nameof(plotTransactionViewModel));

            var exists = await _context.PlotTransaction.DoesEntityExistAsync<PlotTransaction>(p => p.Id == plotTransactionViewModel.Id);

            if (exists)
            {
                const string errorMessage = "A plotTransaction already exists.";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                var plotTransaction = _mapper.Map<PlotTransaction>(plotTransactionViewModel);

                var results = await _context.PlotTransaction.CreateEntityAsync(plotTransaction);

                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to save the PlotTransaction";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the PlotTransaction.");
                return new ValidationResponse("An unexpected error occurred while processing the request.");
            }
        }

        public async Task<ValidationResponse> DeletePlotTransactionAsync(PlotTransactionViewModel plotTransactionViewModel)
        {
            Guard.AgainstNull(plotTransactionViewModel, nameof(plotTransactionViewModel));

            Guard.AgainstEmptyGuid(plotTransactionViewModel.Id, nameof(plotTransactionViewModel.Id));

            try
            {
                var plotTransaction = await _context.PlotTransaction.GetEntityAsync<PlotTransaction>(p => p.Id == plotTransactionViewModel.Id);

                if (plotTransaction == null)
                {
                    string errorMessage = "PlotTransaction not found";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

                await _context.PlotTransaction.DeleteEntityAsync(plotTransaction);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to delete the PlotTransaction";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting the PlotTransaction");
                return new ValidationResponse("An error occurred while deleting the PlotTransaction");
            }
        }

        public async Task<IEnumerable<PlotTransactionViewModel>> GetAllPlotTransactionsAsync()
        {
            try
            {
                var plots = await _context.PlotTransaction.GetAllAsync<PlotTransaction>();

                if (plots == null || !plots.Any())
                {
                    _logger.LogInformation("No plot transactions found");
                    return Enumerable.Empty<PlotTransactionViewModel>();
                }

                return _mapper.Map<IEnumerable<PlotTransactionViewModel>>(plots);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving plot transactions...");
                throw;
            }
        }

        public async Task<PlotTransactionViewModel> GetPlotTransactionByIdAsync(Guid Id)
        {
            Guard.AgainstEmptyGuid(Id, nameof(Id));

            try
            {
                var plotTransaction = await _context.PlotTransaction.GetEntityAsync<PlotTransaction>(p => p.Id == Id);

                Guard.AgainstNull(plotTransaction, nameof(plotTransaction));

                return _mapper.Map<PlotTransactionViewModel>(plotTransaction);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the plotTransaction");
                throw;
            }
        }

        public async Task<ValidationResponse> UpdatePlotTransactionAsync(PlotTransactionViewModel plotTransactionViewModel)
        {
            Guard.AgainstNull(plotTransactionViewModel, nameof(plotTransactionViewModel));

            Guard.AgainstEmptyGuid(plotTransactionViewModel.Id, nameof(plotTransactionViewModel.Id));

            try
            {
                var existingPlot = await _context.PlotTransaction.GetEntityAsync<PlotTransaction>(p => p.Id == plotTransactionViewModel.Id);

                Guard.AgainstNull(plotTransactionViewModel, nameof(existingPlot));

                _mapper.Map(plotTransactionViewModel, existingPlot);
                await _context.PlotTransaction.UpdateEntityAsync(existingPlot);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to update the PlotTransaction";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the PlotTransaction");
                return new ValidationResponse("An error occurred while updating the PlotTransaction");
            }
        }
    }
}
