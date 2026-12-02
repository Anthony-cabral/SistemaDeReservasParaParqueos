using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ParkRD.API.Authentication;
using ParkRD.Application.Contract;
using ParkRD.Application.Services;
using ParkRD.Domain.Entities;
using ParkRD.Infrastructure.Context;
using ParkRD.Infrastructure.Interfaces;
using ParkRD.Infrastructure.Repositories;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if ((builder.Environment.IsEnvironment("Testing") ||
    (builder.Environment.IsDevelopment() && builder.Configuration.GetSection("TestAccounts").Exists())) &&
    !new SqlConnectionStringBuilder(connectionString ?? string.Empty).InitialCatalog.StartsWith("ParkRD_Selenium_", StringComparison.Ordinal))
{
    throw new InvalidOperationException("Las pruebas requieren una base de datos ParkRD_Selenium_.");
}

builder.Services.AddDbContext<DataContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IVehicleRepository, VehicleRepository>();
builder.Services.AddScoped<IParkingRepository, ParkingRepository>();
builder.Services.AddScoped<IReservationRepository, ReservationRepository>();
builder.Services.AddScoped<IWalletRepository, WalletRepository>();
builder.Services.AddScoped<IWalletTransactionRepository, WalletTransactionRepository>();

builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IVehicleService, VehicleService>();
builder.Services.AddScoped<IParkingService, ParkingService>();
builder.Services.AddScoped<IReservationService, ReservationService>();
builder.Services.AddScoped<IWalletService, WalletService>();

builder.Services.AddScoped<IUserAuthenticationService, UserAuthenticationService>();
builder.Services.AddScoped<IPasswordHasher<Users>, PasswordHasher<Users>>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "__Host-ParkRD.Session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = TimeSpan.FromHours(1);
        options.SlidingExpiration = false;
        options.Events.OnValidatePrincipal = async context =>
        {
            var principal = context.Principal;
            var authenticationService = context.HttpContext.RequestServices.GetRequiredService<IUserAuthenticationService>();
            if (int.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) &&
                Guid.TryParse(principal?.FindFirstValue(UserClaims.SecurityStamp), out var stamp) &&
                authenticationService.IsSessionValid(id, stamp))
            {
                return;
            }

            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync();
        };
    });

builder.Services.AddAuthorization(options =>
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) }));
});

builder.Services.AddControllersWithViews(options => options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (args.Contains("--provision-user"))
{
    AccountSetup.ProvisionUser(app.Services, app.Configuration);
    return;
}

if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
{
    AccountSetup.ConfigureTestAccounts(app.Services, app.Configuration);
}

if (app.Environment.IsEnvironment("Testing"))
{
    var databaseName = new SqlConnectionStringBuilder(connectionString).InitialCatalog;
    app.Use(async (context, next) =>
    {
        if (context.Request.Path == "/api/auth/csrf")
        {
            context.Response.Headers["X-ParkRD-Test-Database"] = databaseName;
        }

        await next(context);
    });
}

app.UseHttpsRedirection();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.Run();
