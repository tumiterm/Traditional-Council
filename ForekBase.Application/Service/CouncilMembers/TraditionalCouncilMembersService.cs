// <copyright file="TraditionalCouncilMembersService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    25/04/2025 16:29 PM
// Purpose:         Defines the Traditional Council Members Service

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.Fam;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Family;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.CouncilMembers
{
    /// <summary>
    /// Service responsible for managing traditional council members operations.
    /// </summary>
    public class TraditionalCouncilMembersService : ITraditionalCouncilMembersService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<TraditionalCouncilMembersService> _logger;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="TraditionalCouncilMembersService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public TraditionalCouncilMembersService(IUnitOfWork context, ILogger<TraditionalCouncilMembersService> logger, IMapper mapper)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }
    
        public async Task<ValidationResponse> CreateTraditionalCouncilMemberAsync(TraditionalCouncilMemberViewModel traditionalCouncilMemberViewModel)
        {
            if(traditionalCouncilMemberViewModel == null)
            {
                var errorMessage = string.Format($"Error: traditionalCouncilMemberViewModel is null");
                _logger.LogError(errorMessage);
                throw new InvalidOperationException(errorMessage);
            }

            var exists = await _context.CouncilMembers.DoesEntityExistAsync<Domain.Entities.TraditionalCouncil>(tc => tc.Name == traditionalCouncilMemberViewModel.Name);

            if (exists)
            {
                return new ValidationResponse("council members with this name already exists");
            }

            try
            {
                TraditionalCouncilMembers councilMembers = new()
                {
                    Id = Guid.NewGuid(),    
                    AppointmentDate = traditionalCouncilMemberViewModel.AppointmentDate,
                    TermStart = traditionalCouncilMemberViewModel.TermStart,
                    TermEnd = traditionalCouncilMemberViewModel.TermEnd,
                    Name = traditionalCouncilMemberViewModel.Name,
                    Notes = traditionalCouncilMemberViewModel.Notes,
                    Position = traditionalCouncilMemberViewModel.Position,
                    TraditionalCouncilId = traditionalCouncilMemberViewModel.TraditionalCouncilId,
                    CommunityMember = traditionalCouncilMemberViewModel.CommunityMember,
                    CommunityMemberId = traditionalCouncilMemberViewModel.CommunityMemberId,
                    CreatedBy = "System",
                    CreatedOn = DateTime.UtcNow,
                    ModifiedBy = "System",
                    ModifiedOn = DateTime.UtcNow,
                    IsActive = true,
                    Version = "1.0.0"
                };

                var results = await _context.CouncilMembers.CreateEntityAsync(councilMembers);

                if (results == null)
                {
                    return new ValidationResponse("Something went wrong while creating the councilMembers"); //overload == failure;
                }
                var finalResults = await _context.SaveChangesAsync();

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public Task<ValidationResponse> DeleteTraditionalCouncilMemberAsync(Guid id)
        {
            throw new NotImplementedException();
        }

        public Task<IEnumerable<TraditionalCouncilMemberViewModel>> GetAllTraditionalCouncilMembersAsync()
        {
            throw new NotImplementedException();
        }

        public Task<TraditionalCouncilMemberViewModel> GetTraditionalCouncilMemberAsync(Guid id)
        {
            throw new NotImplementedException();
        }

        public Task<ValidationResponse> UpdateTraditionalCouncilMemberAsync(TraditionalCouncilMemberViewModel traditionalCouncilMemberViewModel)
        {
            throw new NotImplementedException();
        }
    }
}
