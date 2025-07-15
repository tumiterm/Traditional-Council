// <copyright file="CouncillorService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    30/05/2025 15:20 PM
// Purpose:         Defines the CouncillorService implementation

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Municipal
{
    public class CouncillorService : ICouncillorService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<CouncillorService> _logger;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CouncillorService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public CouncillorService(IUnitOfWork context, ILogger<CouncillorService> logger, IMapper mapper)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper;
        }

        public async Task<ValidationResponse> AddCouncillorAsync(CouncillorViewModel councillorViewModel)
        {
            if (councillorViewModel == null)
            {
                return new ValidationResponse("Input data is null");
            }

            var exists = await _context.Ward.DoesEntityExistAsync<Councillor>(c => c.IdNumber == councillorViewModel.IdNumber);

            if (exists)
            {
                return new ValidationResponse("Councillor already exists...");
            }

            try
            {
                var getCouncillor = new Councillor()
                {
                    Id = Guid.NewGuid(),
                    FullName = councillorViewModel.FullName,
                    LastName = councillorViewModel.LastName,
                    IdNumber = councillorViewModel.IdNumber,
                    AppointmentStatus = councillorViewModel.AppointmentStatus,
                    TermStartDate = councillorViewModel.TermStartDate,
                    TermEndDate = councillorViewModel.TermEndDate,
                    Email = councillorViewModel.Email,
                    ContactNumber = councillorViewModel.ContactNumber,
                    CouncillorType = councillorViewModel.CouncillorType,
                    Gender = councillorViewModel.Gender,    
                    Municipality = councillorViewModel.Municipality,
                    MunicipalityId = councillorViewModel.MunicipalityId,
                    PartyAffiliation = councillorViewModel.PartyAffiliation,
                    Race = councillorViewModel.Race,
                    Title = councillorViewModel.Title,
                    ForcedWardFK = councillorViewModel.ForcedWardFK,
                    CreatedBy = "System",
                    CreatedOn = DateTime.UtcNow,
                    IsActive = true,
                    ModifiedBy = "System",
                    ModifiedOn = DateTime.UtcNow,
                    Version = "1.0.0"
                };

                var result = await _context.Councillor.CreateEntityAsync(getCouncillor);

                if (result == null)
                {
                    return new ValidationResponse("Something went wrong while creating the councillor");
                }
                var finalResults = await _context.SaveChangesAsync();

                return new ValidationResponse();

            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public Task<IEnumerable<CouncillorViewModel>> GetAllCouncillorsAsync()
        {
            throw new NotImplementedException();
        }

        public async Task<CouncillorViewModel> GetCouncillorByIdAsync(Guid id)
        {
            if(id == Guid.Empty)
            {
                throw new ArgumentNullException(nameof(id));
            }

            var councillor = await _context.Councillor.GetEntityAsync<Councillor>(c => c.Id == id);

            if (councillor == null)
            {
                throw new Exception("Error: councillor not found");
            }

            return new CouncillorViewModel
            {
                TermEndDate = councillor.TermEndDate,
                TermStartDate = councillor.TermStartDate,
                AppointmentStatus = councillor.AppointmentStatus,
                ContactNumber = councillor.ContactNumber,
                CouncillorType = councillor.CouncillorType,
                Email = councillor.Email,
                FullName = councillor.FullName,
                LastName = councillor.LastName,
                Gender = councillor.Gender,
                IdNumber = councillor.IdNumber,
                Municipality = councillor.Municipality,
                MunicipalityId = councillor.MunicipalityId,
                PartyAffiliation = councillor.PartyAffiliation,
                Race = councillor.Race,
                Title = councillor.Title, 
            };
        }
    }
}
