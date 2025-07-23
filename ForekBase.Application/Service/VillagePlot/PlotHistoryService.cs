// <copyright file="PlotHistoryService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    23/06/2025 12:30 PM
// Purpose:         Defines the PlotHistoryService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.VillagePlot
{
    public class PlotHistoryService : IPlotHistoryService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<PlotHistoryService> _logger;
        private readonly IMapper _mapper;
        #endregion
        public PlotHistoryService(IUnitOfWork context, ILogger<PlotHistoryService> logger,IMapper mapper)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper;
        }
        public async Task<PlotHistoryViewModel> GetPlotHistoryByIdAsync(Guid Id)
        {
            Guard.AgainstEmptyGuid(Id, nameof(Id));

            try
            {
                var plotHistory = await _context.PlotHistory.GetEntityAsync<PlotHistory>(ph => ph.Id == Id);

                Guard.AgainstNull(plotHistory, nameof(plotHistory));

                return _mapper.Map<PlotHistoryViewModel>(plotHistory);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the plotHistory");
                throw;
            }
        }
        public async Task<IEnumerable<PlotHistoryViewModel>> GetPlotHistoryListAsync()
        {
            try
            {
                var plotHistory = await _context.PlotHistory.GetAllAsync<PlotHistory>();

                if (plotHistory == null || !plotHistory.Any())
                {
                    _logger.LogInformation("No plot-history records found");
                    return Enumerable.Empty<PlotHistoryViewModel>();
                }

                return _mapper.Map<IEnumerable<PlotHistoryViewModel>>(plotHistory);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving plot-history...");
                throw;
            }
        }
    }
}

