// <copyright file="CommunityMembersService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    21/04/2025 18:11 PM
// Purpose:         Defines the CommunityMembersService Service

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.Community;
using ForekBase.Domain.Entities.ViewModels.Village;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Community
{

    /// <summary>
    /// Provides implementation for CommunityMembers-related operations.
    /// </summary>
    public class CommunityMembersService : ICommunityMembersService
    {
        #region Fields
        /// <summary>
        /// The unit of work used for accessing repositories and committing changes.
        /// </summary>
        private readonly IUnitOfWork _context;

        /// <summary>
        /// Logger instance for logging service operations and errors.
        /// </summary
        private readonly ILogger<CommunityMembersService> _logger;

        /// <summary>
        /// Auto-Mapper instance for for mapping.
        /// </summary
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CommunityMembersService"/> class.
        /// </summary>
        /// <param name="context">The unit of work for data access and persistence.</param>
        /// <param name="logger">The logger used for logging operations.</param>
        public CommunityMembersService(IUnitOfWork context, ILogger<CommunityMembersService> logger, IMapper mapper)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }
        public async Task<ValidationResponse> AddCommunityMemberAsync(CreateCommunityMemberRequestViewModel request)
        {
            _logger.LogInformation("Adding new community member...");

            if (request == null)
            {
                return new ValidationResponse("Input data is null");
            }

            try
            {
                var exists = await _context.Village.DoesEntityExistAsync<CommunityMember>(cm => cm.IDNumber == request.IDNumber);

                if (exists)
                {
                    return new ValidationResponse("Member already exists");
                }

                var entity = _mapper.Map<CommunityMember>(request);
                var result = await _context.CommunityMembers.CreateEntityAsync(entity);

                if (result == null)
                {
                    return new ValidationResponse("Something went wrong while registering the member");
                }

                var finalResults = await _context.SaveChangesAsync();

                if(!finalResults.IsError)
                {
                    return new ValidationResponse();
                }

                return new ValidationResponse("Database save operation failed.");

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add Community Member");
                return new ValidationResponse("An unexpected error occurred.");
            }
        }

        public Task<bool> DeleteCommunityMemberAsync(Guid id)
        {
            throw new NotImplementedException();
        }

        public Task<IEnumerable<CommunityMemberViewModel>> GetAllCommunityMembersAsync()
        {
            throw new NotImplementedException();
        }

        public Task<CommunityMemberViewModel> GetCommunityMemberByIdAsync(Guid id)
        {
            throw new NotImplementedException();
        }

        public Task<CommunityMemberViewModel> GetCommunityMemberByIdNumberAsync(string idNumber)
        {
            throw new NotImplementedException();
        }
    }
}
