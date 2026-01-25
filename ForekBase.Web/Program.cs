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
using ForekBase.Application.Service.VillagePlotDocument;
using ForekBase.Application.Service.VillagePlotOccupant;
using ForekBase.Application.Service.VillagePlotTransaction;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Alerts;
using ForekBase.Domain.Entities.Finance.Payfast;
using ForekBase.Infrastructure.Data;
using ForekBase.Infrastructure.Repository;
using ForekBase.Infrastructure.Security;
using ForekBase.Web.Hubs;
using ForekBase.Web.Mappings;
using ForekBase.Web.Middleware;
using ForekBase.Web.Middleware.Exceptions;
using ForekBase.Web.ReportConfigs;
using ForekBase.Web.UIHelper;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Reflection;
#endregion

var builder = WebApplication.CreateBuilder(args);
License.LicenseKey = "IRONSUITE.INFO.ELEPHONIC.CO.ZA.17772-BC53BC5C55-DYTGPVK-DR6PXLZ4UY5G-JCYFTRZJQULN-XZVWVK62PVPD-QF4ACBO4I3CN-FAXVWIR4FJVH-MXYAFFWKZ53M-RLQ6NY-TVUQWRF6GECQEA-DEPLOYMENT.TRIAL-4D7EQF.TRIAL.EXPIRES.26.AUG.2025";

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(option =>
{
    option.LoginPath = "/Auth/SignIn";
    option.Cookie.Name = "TribalAppCookie";
});

#region Service Registration
builder.Services.AddControllersWithViews();

builder.Services.AddSession(s =>
{
    s.IdleTimeout = TimeSpan.FromHours(10);
});


builder.Services.AddDbContext<ApplicationDbContext>(options =>
                                                    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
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
builder.Services.AddScoped<IWardService, WardService>();
builder.Services.AddScoped<IOpportunityService, OpportunityService>();
builder.Services.AddScoped<ICommunityMemberOpportunityService, CommunityMemberOpportunityService>();
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<ICouncillorService, CouncillorService>();
builder.Services.AddScoped<IUserAccountService, UserAccountService>();
builder.Services.AddScoped<IPdfService, PdfService>();
builder.Services.AddScoped<IChiefService, ChiefService>();
builder.Services.AddScoped<IServiceProviderService, ServiceProviderService>();
builder.Services.AddScoped<IProjectSubcontractorService, ProjectSubcontractorService>();
builder.Services.AddScoped<ITraditionalCouncilMembersService, TraditionalCouncilMembersService>();
builder.Services.AddScoped<ICemeteryService, CemeteryService>();
builder.Services.AddScoped<IBurialSiteService, BurialSiteService>();
builder.Services.AddScoped<IDeathReportService, DeathReportService>();
builder.Services.AddScoped<IBurialRecordService, BurialRecordService>();
builder.Services.AddScoped<IInitiationSchoolService, InitiationSchoolService>();
builder.Services.AddScoped<ICircumcisionInitiateService, CircumcisionInitiateService>();
builder.Services.AddScoped<ILevyService, LevyService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<ITradingService, TradingService>();
builder.Services.AddScoped<ICommunityMemberLevyService, CommunityMemberLevyService>();
builder.Services.AddScoped<ICulturalEventService, CulturalEventService>();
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
builder.Services.AddScoped<IPayfastService, PayfastService>();
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.Configure<PayFastSettings>(builder.Configuration.GetSection("PayFast"));
builder.Services.AddScoped<ICurrentUserContext, CurrentUserContext>();
builder.Services.AddHostedService<ProductKeyHousekeepingHostedService>();
builder.Services.AddScoped<IPermissionCache, PermissionCache>();
builder.Services.AddHostedService<ControllerActionDiscoveryHostedService>();
builder.Services.AddScoped<IUserRoleService, UserRoleService>();
builder.Services.AddSignalR();
builder.Services.AddMemoryCache();
#endregion

var app = builder.Build();

var controllerActions = Assembly.GetExecutingAssembly()
    .GetTypes()
    .Where(t => typeof(Controller).IsAssignableFrom(t))
    .SelectMany(t => t.GetMethods(BindingFlags.Instance | BindingFlags.DeclaredOnly | BindingFlags.Public))
    .Where(m => m.IsPublic && !m.IsDefined(typeof(NonActionAttribute)))
    .Select(m => new
    {
        Controller = m.DeclaringType.Name.Replace("Controller", ""),
        Action = m.Name
    })
    .ToList();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseMiddleware<ExceptionMiddleware>();
    //app.UseExceptionHandler("Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
else
{
    app.UseMiddleware<ExceptionMiddleware>();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseProductKeyValidation();
app.UseSession();
app.UseAuthentication();
app.UseMiddleware<DbAuthorizationMiddleware>();
app.UseAuthorization();
app.UseCookiePolicy();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Auth}/{action=SignIn}/{id?}");

app.MapHub<UserHub>("/hubs/userCount");
HostingEnvironmentHelper.Initialize(app.Services.GetRequiredService<IWebHostEnvironment>());
app.Run();
