#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Interfaces.Community;
using ForekBase.Application.Common.Interfaces.Licensing;
using ForekBase.Application.Service;
using ForekBase.Application.Service.Alerts;
using ForekBase.Application.Service.Alerts.Email;
using ForekBase.Application.Service.Alerts.SMS;
using ForekBase.Application.Service.Authentication;
using ForekBase.Application.Service.Burial;
using ForekBase.Application.Service.Community;
using ForekBase.Application.Service.CouncilMembers;
using ForekBase.Application.Service.Events;
using ForekBase.Application.Service.Fam;
using ForekBase.Application.Service.Finance;
using ForekBase.Application.Service.Finance.Payfast;
using ForekBase.Application.Service.Initiation;
using ForekBase.Application.Service.Legal;
using ForekBase.Application.Service.Licensing;
using ForekBase.Application.Service.Municipal;
using ForekBase.Application.Service.Opportunitys;
using ForekBase.Application.Service.Permissions;
using ForekBase.Application.Service.Projects;
using ForekBase.Application.Service.TradCouncil;
using ForekBase.Application.Service.Trading;
using ForekBase.Application.Service.TraditionalLeaders;
using ForekBase.Application.Service.VillagePlot;
// The services in this folder declared four different namespaces - VillagePlot,
// VillagePlotDocument, VillagePlotOccupant and VillagePlotTransaction - which is why this file
// needed a using for each. They are all VillagePlot now.
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Alerts;
using ForekBase.Domain.Entities.Finance.Payfast;
using ForekBase.Infrastructure.Data;
using ForekBase.Infrastructure.Data.Seed;
using ForekBase.Infrastructure.Repository;
using ForekBase.Infrastructure.Security;
using ForekBase.Web.Hubs;
using ForekBase.Web.Mappings;
using ForekBase.Web.Middleware;
using ForekBase.Web.Middleware.Exceptions;
using ForekBase.Web.ReportConfigs;
using ForekBase.Web.UIHelper;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.Configuration.UserSecrets;
using System.Reflection;
using System.Threading.RateLimiting;
#endregion

var builder = WebApplication.CreateBuilder(args);

// IronPDF licence key comes from configuration (user-secrets / environment), never
// from source. Left unset, IronPDF runs unlicensed and watermarks its output.
// NOTE: the key previously hardcoded here was a TRIAL key that expired 26 Aug 2025.
var ironPdfLicenseKey = builder.Configuration["IronPdf:LicenseKey"];
if (!string.IsNullOrWhiteSpace(ironPdfLicenseKey))
{
    License.LicenseKey = ironPdfLicenseKey;
}

#region Authentication & Authorization

// Cookies must be Secure-only in any real deployment. In Development they must not be,
// because the launch profile also serves plain HTTP (http://localhost:5042) and
// CookieSecurePolicy.Always makes the antiforgery system *throw* on a non-SSL request
// rather than degrade — which 500s every page. Same reason applies behind a proxy that
// terminates TLS without forwarding X-Forwarded-Proto.
var cookieSecurePolicy = builder.Environment.IsDevelopment()
    ? CookieSecurePolicy.SameAsRequest
    : CookieSecurePolicy.Always;

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Auth/SignIn";
        options.LogoutPath = "/Auth/SignOut";
        options.AccessDeniedPath = "/Auth/SignIn";
        options.Cookie.Name = "TribalAppCookie";

        // Hardening. Previously only the name was set, leaving the cookie without an
        // explicit SameSite policy and transmissible over plain HTTP.
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;          // Lax, not Strict, so the post-login redirect works.
        options.Cookie.SecurePolicy = cookieSecurePolicy;
        options.Cookie.IsEssential = true;

        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;

        // Phase H. The council a user is confined to is carried in this cookie, so without
        // this an administrator could confine somebody and have it take effect only at that
        // person's next sign-in - up to eight hours of an open session that still saw every
        // council, while the screen said the change was saved. See CouncilClaimValidator for
        // why the cookie is rejected rather than quietly re-issued.
        options.Events.OnValidatePrincipal = CouncilClaimValidator.ValidateAsync;
    });

// Defence in depth. The application has no [Authorize] attributes at all, so
// UseAuthorization() previously enforced nothing and DbAuthorizationMiddleware was the
// only perimeter. This fallback policy means an endpoint is authenticated-only unless it
// explicitly opts out with [AllowAnonymous] or [AllowAnonymousDb]; the database layer
// then applies role grants on top.
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

#endregion

#region Service Registration

builder.Services.AddControllersWithViews(options =>
{
    // Antiforgery validation on every unsafe verb rather than per action. 8 of 49 POST
    // actions previously had no [ValidateAntiForgeryToken], and the attribute was
    // commented out at class level on AuthController, leaving sign-in open to CSRF.
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

builder.Services.AddAntiforgery(options =>
{
    // Header name used by the AJAX helper in _Layout, so fetch/jQuery callers can send
    // the token without a form post.
    options.HeaderName = "RequestVerificationToken";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = cookieSecurePolicy;
});

builder.Services.AddSession(options =>
{
    // Was 10 hours, which kept an abandoned session alive well past the auth cookie.
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = cookieSecurePolicy;
    options.Cookie.IsEssential = true;
});

// Brute-force protection for sign-in. Applied with [EnableRateLimiting("login")] on the
// SignIn POST; there was previously no lockout, throttling or attempt tracking at all.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("login", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(5),
            QueueLimit = 0,
        }));
});

// The connection string is checked here rather than left to fail on first use. Registered
// empty, the DbContext builds fine and every request then dies deep inside middleware with
// "The ConnectionString property has not been initialized" and a stack trace through
// ProductKeyValidationMiddleware - which says nothing about what is actually wrong or how to
// fix it.
//
// It goes missing most often because user secrets only load when the environment is
// Development. Run the published output, or launch with ASPNETCORE_ENVIRONMENT unset, and
// appsettings.json supplies the empty string it ships with.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(DescribeMissingConnectionString(builder));
}

// Reports the state of every link in the chain that produces the connection string, rather
// than only that it is absent. "It is empty and the environment is Development" is true and
// useless: it rules out the usual cause and leaves nothing to act on.
//
// The VERDICT goes on the second line, before any of the detail. Visual Studio's exception
// dialog shows about two lines before it truncates, so a diagnostic whose conclusion sits at
// the bottom is a diagnostic nobody can read without resizing the window or pressing Copy
// Details. The detail below it is for the paste, not for the dialog.
static string DescribeMissingConnectionString(WebApplicationBuilder builder)
{
    // The user-secrets id is an attribute on the entry assembly, generated at build time
    // from <UserSecretsId> in the .csproj. No attribute means no secrets are loaded, however
    // correct the secrets file is - and the usual cause is running a different project.
    var entryAssembly = Assembly.GetEntryAssembly();
    var secretsId = entryAssembly?.GetCustomAttribute<UserSecretsIdAttribute>()?.UserSecretsId;

    // APPDATA is per-user. Running the IDE elevated or as another account points this at a
    // different profile, so the secrets file written by `dotnet user-secrets` is not the one
    // the application reads.
    var secretsPath = secretsId == null ? null : PathHelper.GetSecretsPathFromSecretsId(secretsId);
    var secretsFileExists = secretsPath != null && File.Exists(secretsPath);

    // Whether the key is in the file at all, read directly rather than through configuration.
    // This separates "the secret was never set" from "the secret is set and configuration did
    // not pick it up", which have nothing to do with each other.
    var keyIsInTheFile = false;

    if (secretsFileExists)
    {
        try
        {
            using var document = System.Text.Json.JsonDocument.Parse(File.ReadAllText(secretsPath));

            keyIsInTheFile = document.RootElement.TryGetProperty("ConnectionStrings:DefaultConnection", out var flat)
                    && !string.IsNullOrWhiteSpace(flat.GetString())
                || document.RootElement.TryGetProperty("ConnectionStrings", out var nested)
                    && nested.TryGetProperty("DefaultConnection", out var value)
                    && !string.IsNullOrWhiteSpace(value.GetString());
        }
        catch (Exception)
        {
            // An unreadable or malformed secrets file is itself the answer; the provider
            // listing below will show whether configuration managed to load it.
        }
    }

    // The providers configuration is actually reading, in order. If no user-secrets provider
    // is in this list, the file is irrelevant - it was never consulted.
    //
    // Matched on the file name, not the full path: a JsonConfigurationProvider prints only
    // what it was given, and the user-secrets source is added by file name. Matching the full
    // path made this read NO while the provider was plainly in the list below it - a
    // diagnostic that lies is worse than no diagnostic, so this is matched the way the
    // provider actually renders itself.
    var providers = (builder.Configuration as IConfigurationRoot)?.Providers.ToList();
    var secretsProviderLoaded = secretsId != null
        && providers?.Any(p => p is JsonConfigurationProvider json
            && json.Source.Path?.EndsWith("secrets.json", StringComparison.OrdinalIgnoreCase) == true) == true;

    var environmentOverride = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");

    // Ordered so the first thing that is wrong is the thing reported.
    var verdict = true switch
    {
        _ when secretsId == null =>
            "VERDICT: the running assembly has no user-secrets id, so no secrets were loaded. "
            + "Check that the startup project is ForekBase.Web.",
        _ when environmentOverride != null && string.IsNullOrWhiteSpace(environmentOverride) =>
            "VERDICT: the environment variable ConnectionStrings__DefaultConnection is set but empty. "
            + "It overrides user secrets. Clear it.",
        _ when !builder.Environment.IsDevelopment() =>
            $"VERDICT: the environment is '{builder.Environment.EnvironmentName}', not Development, "
            + "so user secrets are never read. Set ASPNETCORE_ENVIRONMENT=Development.",
        _ when !secretsFileExists =>
            $"VERDICT: no secrets file at {secretsPath}. Either it was never written, or this "
            + "process is running as a different user than the one that wrote it.",
        _ when !keyIsInTheFile =>
            "VERDICT: the secrets file exists but has no ConnectionStrings:DefaultConnection value. "
            + "Set it with the command below.",
        _ when !secretsProviderLoaded =>
            "VERDICT: the secrets file holds the value, but configuration never loaded that file. "
            + "The provider list below shows what it did load.",
        _ =>
            "VERDICT: the secrets file holds the value and was loaded, so something later in the "
            + "chain overrode it with an empty value. The provider list below shows the order.",
    };

    var lines = new List<string>
    {
        "No database connection string: ConnectionStrings:DefaultConnection is empty.",
        verdict,
        string.Empty,
        $"  Hosting environment     : {builder.Environment.EnvironmentName}",
        $"  Running as              : {Environment.UserName}",
        $"  Content root            : {builder.Environment.ContentRootPath}",
        $"  Entry assembly          : {entryAssembly?.GetName().Name ?? "(unknown)"}",
        $"  User secrets id         : {secretsId ?? "NOT PRESENT on the entry assembly"}",
        $"  Secrets file            : {secretsPath ?? "(none)"}",
        $"  Secrets file exists     : {(secretsFileExists ? "yes" : "NO")}",
        $"  Key present in the file : {(keyIsInTheFile ? "yes" : "NO")}",
        $"  Secrets file loaded     : {(secretsProviderLoaded ? "yes" : "NO")}",
        environmentOverride switch
        {
            null => "  Environment override    : not set",
            "" => "  Environment override    : SET TO AN EMPTY STRING - this overrides user secrets",
            _ => "  Environment override    : set, and empty or whitespace - this overrides user secrets",
        },
        string.Empty,
        "Configuration providers, in the order they are read (each overrides the one before):",
    };

    if (providers == null)
    {
        lines.Add("  (the configuration root could not be inspected)");
    }
    else
    {
        lines.AddRange(providers.Select(p => $"  - {p}"));
    }

    lines.Add(string.Empty);

    // In Development the command is given ready to paste, with the local database already in
    // it, rather than as a placeholder to fill in. The point of failing here is to get the
    // developer running again, and a <connection string> placeholder still leaves them
    // looking something up. Run it from the solution folder, in your own terminal.
    if (builder.Environment.IsDevelopment())
    {
        lines.Add("To set it up for local development, run this from the solution folder:");
        lines.Add(string.Empty);
        lines.Add("    dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" "
            + "\"Server=(localdb)\\MSSQLLocalDB;Database=tms_local;Trusted_Connection=True;"
            + "MultipleActiveResultSets=true;TrustServerCertificate=True\" --project ForekBase.Web");
        lines.Add("    dotnet user-secrets set \"Seed:AdminPassword\" \"<a password for the bootstrap admin>\" --project ForekBase.Web");
        lines.Add("    dotnet user-secrets set \"License:SkipValidation\" \"true\" --project ForekBase.Web");
        lines.Add(string.Empty);
        lines.Add("Then confirm with: dotnet user-secrets list --project ForekBase.Web");
    }
    else
    {
        lines.Add("    dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"<connection string>\" --project ForekBase.Web");
    }

    lines.Add(string.Empty);
    lines.Add("On a hosted environment, set ConnectionStrings__DefaultConnection instead.");
    lines.Add("See the Configuration section of README.md.");

    return string.Join(Environment.NewLine, lines);
}

builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IVillageService, VillageService>();
builder.Services.AddScoped<ITraditionalCouncilOfficeService, TraditionalCouncilOfficeService>();
builder.Services.AddScoped<IFamilyService, FamilyService>();
builder.Services.AddScoped<IHearingService, HearingService>();
builder.Services.AddScoped<IDisputeService, DisputeService>();
builder.Services.AddScoped<ITraditionalCouncilService, TraditionalCouncilService>();
builder.Services.AddScoped<ICommunityMembersService, CommunityMembersService>();
builder.Services.AddScoped<IMunicipalityService, MunicipalityService>();
builder.Services.AddScoped<IHeadsmenService, HeadsmenService>();
builder.Services.AddScoped<IVillageSectionService, VillageSectionService>();
builder.Services.AddScoped<IHeadmanJurisdictionService, HeadmanJurisdictionService>();
builder.Services.AddScoped<IWardService, WardService>();
builder.Services.AddScoped<IOpportunityService, OpportunityService>();
builder.Services.AddScoped<ICommunityMemberOpportunityService, CommunityMemberOpportunityService>();
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<ICouncillorService, CouncillorService>();
builder.Services.AddScoped<ICouncilMunicipalWardService, CouncilMunicipalWardService>();
builder.Services.AddScoped<IUserAccountService, UserAccountService>();
builder.Services.AddScoped<IPdfService, PdfService>();
builder.Services.AddScoped<IChiefService, ChiefService>();
builder.Services.AddScoped<IServiceProviderService, ServiceProviderService>();
builder.Services.AddScoped<IProjectSubcontractorService, ProjectSubcontractorService>();
builder.Services.AddScoped<ITraditionalCouncilMembersService, TraditionalCouncilMembersService>();
builder.Services.AddScoped<ICouncilPositionService, CouncilPositionService>();
builder.Services.AddScoped<ICouncilCommitteeService, CouncilCommitteeService>();
builder.Services.AddScoped<ICouncilMemberAccountService, CouncilMemberAccountService>();
builder.Services.AddScoped<ICouncilComplianceService, CouncilComplianceService>();
builder.Services.AddScoped<ICemeteryService, CemeteryService>();
builder.Services.AddScoped<IBurialSiteService, BurialSiteService>();
builder.Services.AddScoped<IDeathReportService, DeathReportService>();
builder.Services.AddScoped<IBurialRecordService, BurialRecordService>();
builder.Services.AddScoped<IYardBurialApprovalService, YardBurialApprovalService>();
builder.Services.AddScoped<IInitiationSchoolService, InitiationSchoolService>();
builder.Services.AddScoped<ICircumcisionInitiateService, CircumcisionInitiateService>();
builder.Services.AddScoped<ILevyService, LevyService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<ITradingService, TradingService>();
builder.Services.AddScoped<ICommunityMemberLevyService, CommunityMemberLevyService>();
builder.Services.AddScoped<ICulturalEventService, CulturalEventService>();
builder.Services.AddScoped<ICulturalCeremonyTypeService, CulturalCeremonyTypeService>();
builder.Services.AddScoped<IPlotService, PlotService>();
builder.Services.AddScoped<IPlotHistoryService, PlotHistoryService>();
builder.Services.AddScoped<IPlotOccupantService, PlotOccupantService>();
builder.Services.AddScoped<IPlotDocumentService, PlotDocumentService>();
builder.Services.AddScoped<IPlotTransactionService, PlotTransactionService>();
builder.Services.AddScoped<IBeneficiaryService, BeneficiaryService>();
builder.Services.AddAutoMapper(typeof(MappingProfiles));
builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<IEmailSender, SmtpEmailSender>();
builder.Services.AddTransient<IEmailTemplateService, EmailTemplateService>();
builder.Services.AddHttpClient<ISmsSender, WinSmsMessageSender>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<ITenantService, TenantService>();
builder.Services.AddScoped<IProductKeyService, ProductKeyService>();
// Registered with a typed HttpClient: the service now posts notifications back to
// PayFast for server-to-server verification before any payment is settled.
builder.Services.AddHttpClient<IPayfastService, PayfastService>();
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.Configure<PayFastSettings>(builder.Configuration.GetSection("PayFast"));
builder.Services.AddScoped<ICurrentUserContext, CurrentUserContext>();

// Resolves the tenant whose rows a request may touch. ApplicationDbContext reads this
// to build its global query filters and to stamp new rows, so without it every council
// could read every other council's data.
builder.Services.AddScoped<ITenantContext, TenantContext>();

// Phase H. Resolves the council a confined user is held to, which the tenant above cannot
// answer: a tenant is a licensing boundary and holds many councils, so tenant isolation
// stopped one customer reading another's and did nothing about a clerk of one council
// reading another council's inside the same tenant.
builder.Services.AddScoped<ICouncilContext, CouncilContext>();
builder.Services.AddHostedService<ProductKeyHousekeepingHostedService>();

// MUST be a singleton: it caches the permission graph in instance fields, so a scoped
// registration meant the whole graph was re-read from SQL on every request.
builder.Services.AddSingleton<IPermissionCache, PermissionCache>();

// Order matters. Discovery populates ControllerAction; the seeder then grants those
// actions to SuperAdmin. Hosted services start sequentially in registration order.
builder.Services.AddHostedService<ControllerActionDiscoveryHostedService>();
builder.Services.AddHostedService<DatabaseSeederHostedService>();

builder.Services.AddScoped<IUserRoleService, UserRoleService>();
builder.Services.AddSignalR();
builder.Services.AddMemoryCache();
// Liveness only. Both DbAuthorizationMiddleware and the licence middleware already
// exempt /health by path, but nothing ever mapped it. A database readiness probe needs
// the HealthChecks.EntityFrameworkCore package and belongs with the Phase 5 ops work.
builder.Services.AddHealthChecks();

// The app is hosted out-of-process behind IIS, which terminates TLS. Without this the
// forwarded scheme is lost and UseHttpsRedirection can bounce an already-secure request.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

#endregion

var app = builder.Build();

#region Database preparation

// Apply pending migrations before the server accepts traffic. There was previously no
// Migrate() call and no seeding, so deployment depended on undocumented manual steps.
//
// Set Database:MigrateOnStartup to false where migrations are applied by a release
// pipeline instead, so a deployment cannot silently alter the schema.
if (app.Configuration.GetValue("Database:MigrateOnStartup", true))
{
    await using var migrationScope = app.Services.CreateAsyncScope();
    var migrationLogger = migrationScope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var dbContext = migrationScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await dbContext.Database.MigrateAsync();
        migrationLogger.LogInformation("Database migrations are up to date.");
    }
    catch (Exception ex)
    {
        // Surfaced rather than swallowed, but startup continues so the failure is
        // diagnosable from the running app's logs instead of a silent crash loop.
        migrationLogger.LogCritical(ex, "Applying database migrations failed. The application may not work correctly.");
    }
}

#endregion

#region HTTP pipeline

app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    // The custom middleware was previously registered in both branches, so this page was
    // never reachable and developers saw a generic error instead of the real exception.
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseMiddleware<ExceptionMiddleware>();
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseRateLimiter();
app.UseCookiePolicy();
app.UseSession();

// Authentication, then framework authorization, then the database permission layer.
//
// The previous order ran DbAuthorizationMiddleware before UseAuthorization(). An
// unauthenticated visitor was answered with a bare "Access denied" 403 instead of being
// challenged and redirected to the login page. Authorization now runs first so anonymous
// requests get a redirect, and the database layer only has to rule on role grants for
// users who are already signed in.
app.UseAuthentication();
app.UseAuthorization();
app.UseProductKeyValidation();
app.UseMiddleware<DbAuthorizationMiddleware>();

app.MapHealthChecks("/health").AllowAnonymous();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Auth}/{action=SignIn}/{id?}");

app.MapHub<UserHub>("/hubs/userCount");

#endregion

HostingEnvironmentHelper.Initialize(app.Services.GetRequiredService<IWebHostEnvironment>());
app.Run();
