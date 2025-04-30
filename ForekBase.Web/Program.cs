#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Interfaces.Community;
using ForekBase.Application.Service;
using ForekBase.Application.Service.Community;
using ForekBase.Application.Service.Fam;
using ForekBase.Application.Service.Legal;
using ForekBase.Application.Service.TradCouncil;
using ForekBase.Domain.Entities;
using ForekBase.Infrastructure.Data;
using ForekBase.Infrastructure.Repository;
using ForekBase.Web.Mappings;
using Microsoft.EntityFrameworkCore;
#endregion

var builder = WebApplication.CreateBuilder(args);

#region Service Registration
builder.Services.AddControllersWithViews();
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
builder.Services.AddAutoMapper(typeof(MappingProfiles));
builder.Services.AddHttpContextAccessor();
#endregion

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
