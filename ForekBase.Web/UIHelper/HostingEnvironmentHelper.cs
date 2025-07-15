// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    07/Jul/2025 12:11 PM
// Purpose:         Defines the HostingEnvironmentHelper Class

namespace ForekBase.Web.UIHelper
{
    /// <summary>
    /// Provides a static reference to the application's <see cref="IWebHostEnvironment"/>.
    /// This is useful for accessing environment-specific paths like wwwroot from static classes.
    /// </summary>
    public static class HostingEnvironmentHelper
    {
        /// <summary>
        /// Gets the current <see cref="IWebHostEnvironment"/> instance.
        /// </summary>
        public static IWebHostEnvironment WebHostEnvironment { get; private set; }

        /// <summary>
        /// Initializes the <see cref="WebHostEnvironment"/> property.
        /// This should be called once during application startup (e.g., in Program.cs).
        /// </summary>
        /// <param name="env">The <see cref="IWebHostEnvironment"/> instance provided by the framework.</param>
        public static void Initialize(IWebHostEnvironment env)
        {
            WebHostEnvironment = env;
        }
    }
}

