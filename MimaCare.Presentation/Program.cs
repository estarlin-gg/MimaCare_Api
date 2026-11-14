using FluentValidation;
using FluentValidation.AspNetCore;
using Mapster;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MimaCare.Application.Common;
using MimaCare.Application.Interface;
using MimaCare.Application.Mappers;
using MimaCare.Application.Services;
using MimaCare.Application.Validators.Clinic;
using MimaCare.Domain.Entities;
using MimaCare.Infrastructure.Context;
using MimaCare.Infrastructure.Repositories;
using MimaCare.Infrastructure.Repositories.Abstraction;
using MimaCare.Infrastructure.Seed;
using Scalar.AspNetCore;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Npgsql;
using MimaCare.Presentation.Middlewares;
using MimaCare.Domain.Interfaces;
using MimaCare.Infrastructure.Persistence;
using MimaCare.Presentation.Configuration;
using MimaCare.Presentation.Security;
using MimaCare.Presentation.WhatsApp;
using MimaCare.Presentation.Workers;

var builder = WebApplication.CreateBuilder(args);


// CONFIGURATION (local PostgreSQL en Development, Supabase en Production)

// Resuelve la cadena de conexión (ConnectionStrings:DefaultConnection, DATABASE_URL
// o SUPABASE_DB_*) y la clave Jwt:Key (Jwt__Key o SUPABASE_JWT_SECRET).
AppConfiguration.Apply(builder.Configuration, builder.Environment);


// DATABASE

builder.Services.AddDbContext<MimaCareContext>(options =>
{
    options.UseNpgsql(
        builder.Configuration.GetConnectionString(
            "DefaultConnection"));
});


// IDENTITY

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
    {
        options.Password.RequiredLength = 6;
        options.Password.RequireUppercase = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireDigit = false;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddEntityFrameworkStores<MimaCareContext>()
    .AddDefaultTokenProviders();


// JWT

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.SaveToken = true;

        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = false,
                ValidateAudience = false,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,

                IssuerSigningKey =
                    new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(
                            builder.Configuration["Jwt:Key"]!
                        )
                    ),

                ClockSkew = TimeSpan.Zero,

                RoleClaimType = ClaimTypes.Role
            };

        // Reject JWTs revoked through the logout endpoint.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var principal = context.Principal;

                if (principal == null)
                {
                    return;
                }

                var jti =
                    principal.FindFirst(JwtRegisteredClaimNames.Jti)?.Value
                    ?? principal.FindFirst(ClaimTypes.SerialNumber)?.Value;

                if (string.IsNullOrEmpty(jti))
                {
                    // Legacy token issued before revocation support.
                    return;
                }

                var revokedTokens = context.HttpContext.RequestServices
                    .GetRequiredService<IRevokedTokenRepository>();

                if (await revokedTokens.IsRevokedAsync(jti))
                {
                    context.Fail("Token has been revoked.");
                }
            }
        };
    });
builder.Services.AddAuthorization();


// PASSWORD RESET OPTIONS

builder.Services.Configure<PasswordResetOptions>(options =>
{
    // No email provider is configured: expose reset tokens in Development only.
    options.ExposeResetToken = builder.Environment.IsDevelopment();
});


// MAPSTER

TypeAdapterConfig.GlobalSettings.Scan(
    typeof(ClinicMapper).Assembly
);


// FLUENT VALIDATION

builder.Services
    .AddFluentValidationAutoValidation();

builder.Services
    .AddValidatorsFromAssemblyContaining<
        RegisterClinicDtoValidator>();


// SERVICES

builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddScoped<IDoctorService, DoctorService>();

builder.Services.AddScoped<IAppointmentService, AppointmentService>();

builder.Services.AddScoped<IPatientService, PatientService>();

builder.Services.AddScoped<IDoctorScheduleService, DoctorScheduleService>();

builder.Services.AddScoped<ISpecialtyService, SpecialtyService>();

builder.Services.AddScoped<IUserService, UserService>();

builder.Services.AddScoped<ISubscriptionPlanService, SubscriptionPlanService>();

builder.Services.AddScoped<IBranchService, BranchService>();

builder.Services.AddScoped<IClinicService, ClinicService>();

builder.Services.AddScoped<IAppointmentReminderService, AppointmentReminderService>();

builder.Services.AddScoped<IAppointmentResponseService, AppointmentResponseService>();


// WHATSAPP
// Meta Cloud API con un número propio por clínica. El Super carga el número,
// el PhoneNumberId y el token de cada clínica (el token se cifra en la BD).
// Si WhatsApp:Enabled=false, el canal trabaja en modo simulación (solo log).

builder.Services.Configure<WhatsAppOptions>(
    builder.Configuration.GetSection("WhatsApp"));

builder.Services.AddSingleton<ISecretProtector, AesSecretProtector>();

builder.Services.AddScoped<IWhatsAppCredentialsProvider, WhatsAppCredentialsProvider>();

builder.Services.AddHttpClient<IWhatsAppService, MetaWhatsAppService>();

builder.Services.AddHostedService<AppointmentReminderWorker>();


// REPOSITORIES

builder.Services.AddScoped<IClinicRepository, ClinicRepository>();

builder.Services.AddScoped<IDoctorRepository, DoctorRepository>();

builder.Services.AddScoped<IPatientRepository,PatientRepository>();

builder.Services.AddScoped<IAppointmentRepository, AppointmentRepository>();

builder.Services.AddScoped<IAppointmentConfirmationRepository, AppointmentConfirmationRepository>();

builder.Services.AddScoped<IDoctorScheduleRepository, DoctorScheduleRepository>();

builder.Services.AddScoped<ISpecialtyRepository, SpecialtyRepository>();

builder.Services.AddScoped<IRevokedTokenRepository, RevokedTokenRepository>();

builder.Services.AddScoped<ISubscriptionPlanRepository, SubscriptionPlanRepository>();

builder.Services.AddScoped<IBranchRepository, BranchRepository>();

builder.Services.AddScoped<IDoctorBranchRepository, DoctorBranchRepository>();

builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

builder.Services.AddScoped(
    typeof(IRepository<>),
    typeof(Repository<>)
);


// HTTP CONTEXT

builder.Services.AddHttpContextAccessor();


// CONTROLLERS

builder.Services.AddControllers();


// CORS
// Por defecto se aceptan peticiones desde CUALQUIER origen: la autenticación va
// por Bearer token (no por cookies), así que abrir CORS no expone sesiones.
// Se refleja el Origin de la petición (compatible con withCredentials).
//
// Si algún día quieres restringirlo, define Cors__AllowedOrigins con la lista
// separada por comas: Cors__AllowedOrigins=https://mi-frontend.com,http://localhost:5173

var allowedOrigins = builder.Configuration["Cors:AllowedOrigins"]?
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    .Where(origin => origin != "*")
    .ToArray();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyHeader().AllowAnyMethod();

        if (allowedOrigins is { Length: > 0 })
        {
            policy.WithOrigins(allowedOrigins).AllowCredentials();
        }
        else
        {
            policy.SetIsOriginAllowed(_ => true).AllowCredentials();
        }
    });
});


// OPEN API

builder.Services.AddOpenApi();


var app = builder.Build();


// MIGRATE DATABASE

var startupLogger = app.Services
    .GetRequiredService<ILoggerFactory>()
    .CreateLogger("MimaCare.Startup");

startupLogger.LogInformation(
    "Entorno {Environment} | Base de datos {Database}",
    app.Environment.EnvironmentName,
    AppConfiguration.DescribeTarget(
        app.Configuration.GetConnectionString("DefaultConnection")!));

var whatsAppOptions =
    app.Configuration.GetSection("WhatsApp").Get<WhatsAppOptions>()
    ?? new WhatsAppOptions();

startupLogger.LogInformation(
    "WhatsApp: {Mode} | zona horaria {TimeZone} | worker {Worker}. " +
    "Webhook: POST /api/whatsapp/webhook",
    whatsAppOptions.IsSimulation
        ? "modo simulación (WhatsApp:Enabled=false, los mensajes solo se registran)"
        : "Meta Cloud API con número propio por clínica",
    whatsAppOptions.TimeZone,
    whatsAppOptions.WorkerEnabled
        ? $"cada {whatsAppOptions.WorkerIntervalMinutes} min"
        : "desactivado");

if (!whatsAppOptions.IsSimulation &&
    string.IsNullOrWhiteSpace(whatsAppOptions.TokenEncryptionKey))
{
    startupLogger.LogWarning(
        "WhatsApp:TokenEncryptionKey no está configurada: no se podrán guardar " +
        "los tokens de Meta de las clínicas.");
}

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider
        .GetRequiredService<MimaCareContext>();

    await DatabaseBootstrapper.ApplyMigrationsAsync(context, startupLogger);
}


// SEED ROLES

using (var scope = app.Services.CreateScope())
{
    var roleManager =
        scope.ServiceProvider
            .GetRequiredService<
                RoleManager<IdentityRole<Guid>>>();

    await DatabaseBootstrapper.RunAsync(
        "RoleSeeder",
        () => RoleSeeder.SeedAsync(roleManager),
        startupLogger);
}

// Crea/promueve el usuario Super solo si se configuró SuperUser:Email y
// SuperUser:Password (variables SuperUser__Email / SuperUser__Password).
using (var scope = app.Services.CreateScope())
{
    await DatabaseBootstrapper.RunAsync(
        "SuperUserSeeder",
        () => SuperUserSeeder.SeedAsync(
            scope.ServiceProvider,
            app.Configuration["SuperUser:Email"],
            app.Configuration["SuperUser:Password"],
            app.Configuration["SuperUser:ClinicId"],
            startupLogger),
        startupLogger);
}

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider
        .GetRequiredService<MimaCareContext>();

    await DatabaseBootstrapper.RunAsync(
        "SpecialtySeeder",
        () => SpecialtySeeder.SeedAsync(context),
        startupLogger);
}

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider
        .GetRequiredService<MimaCareContext>();

    await DatabaseBootstrapper.RunAsync(
        "SubscriptionPlanSeeder",
        () => SubscriptionPlanSeeder.SeedAsync(context),
        startupLogger);
}


// DEVELOPMENT

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.MapScalarApiReference();
}


// MIDDLEWARE

// NOTE: UseHttpsRedirection() was removed: the 307 redirect to the HTTPS port
// makes clients drop the Authorization header and fail with 401 on HTTP.

app.UseExceptionMiddleware();

app.UseCors();

app.UseAuthentication();

app.UseAuthorization();


// ENDPOINTS

app.MapGet("/health", async (MimaCareContext context) =>
{
    var canConnect = await context.Database.CanConnectAsync();

    return canConnect
        ? Results.Ok(new { status = "ok", database = "up" })
        : Results.Json(new { status = "degraded", database = "down" }, statusCode: 503);
});

app.MapControllers();

app.Run();