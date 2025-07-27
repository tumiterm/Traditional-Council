// <copyright file="EntityNotFoundException.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    27/Jul/2025 17:33 PM
// Purpose:         Defines the EntityNotFoundException.


using System;

namespace ForekBase.Application.Exceptions
{
    /// <summary>
    /// Custom exception for entity not found scenarios.
    /// </summary>
    public class EntityNotFoundException : Exception
    {
        public EntityNotFoundException(string message) : base(message) { }
    }
}
