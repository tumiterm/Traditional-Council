// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the ApplicationDbContextFactory class

#region Usings
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using System;
#endregion

namespace ForekBase.Infrastructure.Data
{
    /// <summary>
    /// Supplies an <see cref="ApplicationDbContext"/> to the EF Core command-line tools.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Without a design-time factory, <c>dotnet ef</c> builds the web application's host to
    /// obtain the context. Because <c>Program.cs</c> uses top-level statements and applies
    /// migrations before <c>app.Run()</c>, that would execute the startup migration against
    /// whatever connection string the environment resolves to — so merely running
    /// <c>dotnet ef migrations add</c> could migrate production. This factory short-circuits
    /// that: the tools use it and never execute <c>Program.cs</c>.
    /// </para>
    /// <para>
    /// The target database must be named explicitly, which keeps tooling deliberate:
    /// </para>
    /// <code>
    /// $env:ConnectionStrings__DefaultConnection = "&lt;connection string&gt;"
    /// dotnet ef database update --project ForekBase.Infrastructure --startup-project ForekBase.Web
    /// </code>
    /// <para>
    /// Adding a migration only needs the model, not a reachable server, so the LocalDB
    /// fallback is sufficient for <c>migrations add</c>.
    /// </para>
    /// </remarks>
    public sealed class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
    {
        /// <summary>Connection used when none is supplied by the environment.</summary>
        private const string LocalDbFallback =
            @"Server=(localdb)\MSSQLLocalDB;Database=TradCouncilDb;Trusted_Connection=True;MultipleActiveResultSets=True";

        /// <summary>
        /// Creates the context used by the EF Core tools.
        /// </summary>
        /// <param name="args">Arguments passed by the tooling; unused.</param>
        /// <returns>A context bound to the design-time connection string.</returns>
        public ApplicationDbContext CreateDbContext(string[] args)
        {
            var supplied =
                Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
                ?? Environment.GetEnvironmentVariable("TMS_DESIGN_TIME_CONNECTION");

            var connectionString = supplied ?? LocalDbFallback;

            // Said out loud, because the fallback is a different database from the one the
            // application runs against, and `dotnet ef database update` with no environment
            // variable set will quietly migrate it instead. Silence there reads as success
            // against the wrong database - the target is never worth guessing at.
            Console.Error.WriteLine(
                supplied == null
                    ? "[ef] No ConnectionStrings__DefaultConnection set. Using the design-time "
                      + "fallback database 'TradCouncilDb' on (localdb)\\MSSQLLocalDB. Set the "
                      + "environment variable to target another database."
                    : $"[ef] Using the supplied connection: {DescribeTarget(connectionString)}");

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlServer(connectionString)
                .Options;

            return new ApplicationDbContext(options);
        }

        /// <summary>
        /// Names the server and database a connection string points at, and nothing else.
        /// </summary>
        /// <param name="connectionString">The connection string to describe.</param>
        /// <returns>A short description safe to print.</returns>
        /// <remarks>
        /// Built from the parsed keywords rather than echoed, so a password or token in the
        /// string never reaches the console or a build log.
        /// </remarks>
        private static string DescribeTarget(string connectionString)
        {
            try
            {
                var builder = new SqlConnectionStringBuilder(connectionString);
                return $"database '{builder.InitialCatalog}' on '{builder.DataSource}'";
            }
            catch (Exception)
            {
                return "an unparseable connection string";
            }
        }
    }
}
