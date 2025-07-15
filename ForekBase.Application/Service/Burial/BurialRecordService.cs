// <copyright file="BurialRecordService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    18/Jun/2025 20:39 PM
// Purpose:         Defines the BurialRecordService.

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

namespace ForekBase.Application.Service.Burial
{
    /// <summary>
    /// Service responsible for managing Burial-Records operations.
    /// </summary>
    public class BurialRecordService : IBurialRecordService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<BurialRecordService> _logger;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="BurialRecordService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public BurialRecordService(IUnitOfWork context, ILogger<BurialRecordService> logger, IMapper mapper)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <summary>
        /// Asynchronously retrieves all Burial-Records from the database.
        /// </summary>
        /// <returns>An <see cref="IEnumerable{BurialRecordViewModel}"/> containing all Burial-Records, or an empty collection if none are found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<IEnumerable<BurialRecordViewModel>> GetAllBurialRecordsAsync()
        {
            try
            {
                var burialRecords = await _context.BurialRecord.GetAllAsync<BurialRecord>(includes: "DeathReport,BurialSite,ServiceProviders");

                if (burialRecords == null || !burialRecords.Any())
                {
                    _logger.LogInformation("No burial-Records found");
                    return Enumerable.Empty<BurialRecordViewModel>();
                }

                return _mapper.Map<IEnumerable<BurialRecordViewModel>>(burialRecords);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving burial-Records");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a Burial-Record by its unique identifier.
        /// </summary>
        /// <param name="Id">The unique identifier of the Burial-Record to retrieve.</param>
        /// <returns>A <see cref="BurialRecordViewModel"/> representing the Burial-Record, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<BurialRecordViewModel> GetBurialRecordByIdAsync(Guid Id)
        {
            Guard.AgainstEmptyGuid(Id, nameof(Id));

            try
            {
                var burialRecords = await _context.BurialRecord.GetEntityAsync<BurialRecord>(br => br.Id == Id, includes: "DeathReport,BurialSite,ServiceProviders");
                Guard.AgainstNull(burialRecords, nameof(burialRecords));

                return _mapper.Map<BurialRecordViewModel>(burialRecords);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the buria-record");
                throw;
            }
        }
    }
}
