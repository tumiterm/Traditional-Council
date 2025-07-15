// <copyright file="OpportunityService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    04/Jun/2025 11:23 AM
// Purpose:         Defines the OpportunityService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.Opportunitys;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.Projects;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Projects
{
    /// <summary>
    /// Service responsible for managing opportunity operations.
    /// </summary>
    public class OpportunityService : IOpportunityService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<OpportunityService> _logger;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="ProjectService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public OpportunityService(IUnitOfWork context, ILogger<OpportunityService> logger, IMapper mapper)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        public async Task<ValidationResponse> AddOpportunityAsync(OpportunityViewModel opportunityViewModel)
        {
            if (opportunityViewModel == null)
            {
                string errorMessage = string.Format("Input data is null");
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            var exists = await _context.Project.DoesEntityExistAsync<Opportunity>(o => o.Name == opportunityViewModel.Name && o.ProjectId == opportunityViewModel.ProjectId);

            if (exists)
            {
                string errorMessage = string.Format("Project with this name already exists");
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                opportunityViewModel.Id = Guid.NewGuid();
                var project = _mapper.Map<Opportunity>(opportunityViewModel);

                var results = await _context.Project.CreateEntityAsync(project);

                if (results == null)
                {
                    string errorMessage = string.Format("Something went wrong while creating the project");
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage); 
                }
                var finalResults = await _context.SaveChangesAsync();

                return new ValidationResponse(); //no overload == success;

            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while adding the project.", ex);
            }
        }

        public Task<ValidationResponse> DeleteOpportunityAsync(OpportunityViewModel OpportunityViewModel)
        {
            throw new NotImplementedException();
        }

        public async Task<IEnumerable<OpportunityViewModel>> GetAllOpportunitysAsync()
        {
            var opportunities = await _context.Opportunity.GetAllAsync<Opportunity>(includes: "Project");

            if(opportunities == null || !opportunities.Any())
            {
                _logger.LogInformation("No opportunityies available...");
                return Enumerable.Empty<OpportunityViewModel>();
            }

            var getOpportunities = _mapper.Map<IEnumerable<OpportunityViewModel>>(opportunities);

            return getOpportunities;
        }

        public Task<OpportunityViewModel> GetOpportunityByIdAsync(Guid Id)
        {
            throw new NotImplementedException();
        }

        public Task<ValidationResponse> UpdateOpportunityAsync(OpportunityViewModel OpportunityViewModel)
        {
            throw new NotImplementedException();
        }
    }
}
