// <copyright file="PlotDocumentService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    23/06/2025 12:51 PM
// Purpose:         Defines the PlotDocumentService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.VillagePlotDocument;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.VillagePlot
{
    public class PlotDocumentService : IPlotDocumentService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<PlotDocumentService> _logger;
        private readonly IMapper _mapper;
        #endregion
        public PlotDocumentService(IUnitOfWork context, ILogger<PlotDocumentService> logger,IMapper mapper)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper;
        }
       
        public async Task<ValidationResponse> AddPlotDocumentAsync(PlotDocumentViewModel plotDocumentViewModel)
        {
            Guard.AgainstNull(plotDocumentViewModel, nameof(plotDocumentViewModel));

            var exists = await _context.PlotDocument.DoesEntityExistAsync<PlotDocument>(pd => pd.Id == plotDocumentViewModel.Id);

            if (exists)
            {
                const string errorMessage = "This plot-document is already registered and existing.";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                var plotDocument = _mapper.Map<PlotDocument>(plotDocumentViewModel);

                var results = await _context.PlotDocument.CreateEntityAsync(plotDocument);

                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to save the plotDocument";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the plotDocument.");
                return new ValidationResponse("An unexpected error occurred while processing the request.");
            }
        }

        public async Task<ValidationResponse> DeletePlotDocumentAsync(PlotDocumentViewModel plotDocumentViewModel)
        {
            Guard.AgainstNull(plotDocumentViewModel, nameof(plotDocumentViewModel));

            Guard.AgainstEmptyGuid(plotDocumentViewModel.Id, nameof(plotDocumentViewModel.Id));

            try
            {
                var plotDocument = await _context.Plot.GetEntityAsync<PlotDocument>(pd => pd.Id == plotDocumentViewModel.Id);

                if (plotDocument == null)
                {
                    string errorMessage = "plotDocument not found";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

                await _context.PlotDocument.DeleteEntityAsync(plotDocument);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to delete the plotDocument";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting the plotDocument");
                return new ValidationResponse("An error occurred while deleting the plotDocument");
            }
        }

        public async Task<IEnumerable<PlotDocumentViewModel>> GetAllPlotDocumentsAsync()
        {
            try
            {
                var plotDocuments = await _context.PlotDocument.GetAllAsync<PlotDocument>();

                if (plotDocuments == null || !plotDocuments.Any())
                {
                    _logger.LogInformation("No plots document(s) found");
                    return Enumerable.Empty<PlotDocumentViewModel>();
                }

                return _mapper.Map<IEnumerable<PlotDocumentViewModel>>(plotDocuments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving document(s)...");
                throw;
            }
        }

        public async Task<PlotDocumentViewModel> GetPlotDocumentByIdAsync(Guid Id)
        {
            Guard.AgainstEmptyGuid(Id, nameof(Id));

            try
            {
                var plotDocument = await _context.PlotDocument.GetEntityAsync<PlotDocument>(pd => pd.Id == Id);

                Guard.AgainstNull(plotDocument, nameof(plotDocument));

                return _mapper.Map<PlotDocumentViewModel>(plotDocument);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the plot-document");
                throw;
            }
        }

        public async Task<ValidationResponse> UpdatePlotDocumentAsync(PlotDocumentViewModel plotDocumentViewModel)
        {
            Guard.AgainstNull(plotDocumentViewModel, nameof(plotDocumentViewModel));

            Guard.AgainstEmptyGuid(plotDocumentViewModel.Id, nameof(plotDocumentViewModel.Id));

            try
            {
                var existingPlotDocument = await _context.PlotDocument.GetEntityAsync<PlotDocument>(pd => pd.Id == plotDocumentViewModel.Id);

                Guard.AgainstNull(plotDocumentViewModel, nameof(existingPlotDocument));

                _mapper.Map(plotDocumentViewModel, existingPlotDocument);
                await _context.PlotDocument.UpdateEntityAsync(existingPlotDocument);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to update the plot-document";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the plot-document");
                return new ValidationResponse("An error occurred while updating the plot-document");
            }
        }
    }
}
