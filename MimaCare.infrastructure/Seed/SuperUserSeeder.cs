using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MimaCare.Domain.Entities;
using MimaCare.Infrastructure.Constants;
using MimaCare.Infrastructure.Context;

namespace MimaCare.Infrastructure.Seed
{
    /// <summary>
    /// Crea (o promueve) el usuario Super que administra los planes y el
    /// WhatsApp de las clínicas. Solo se ejecuta si se definen
    /// SuperUser:Email y SuperUser:Password en la configuración/entorno, así
    /// que las credenciales quedan fuera del repositorio.
    /// </summary>
    public static class SuperUserSeeder
    {
        public static async Task SeedAsync(
            IServiceProvider services,
            string? email,
            string? password,
            string? clinicId,
            ILogger logger)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                return;
            }

            email = email.Trim();

            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var context = services.GetRequiredService<MimaCareContext>();

            var user = await userManager.FindByEmailAsync(email);

            if (user == null)
            {
                var targetClinicId = await ResolveClinicIdAsync(context, clinicId);

                if (targetClinicId == Guid.Empty)
                {
                    logger.LogWarning(
                        "No se puede crear el usuario Super {Email}: no hay clínicas en la base de datos.",
                        email);
                    return;
                }

                user = new ApplicationUser
                {
                    Id = Guid.NewGuid(),
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FirstName = "Super",
                    LastName = "Admin",
                    ClinicId = targetClinicId,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                var created = await userManager.CreateAsync(user, password);

                if (!created.Succeeded)
                {
                    logger.LogError(
                        "No se pudo crear el usuario Super {Email}: {Errors}",
                        email,
                        string.Join("; ", created.Errors.Select(e => e.Description)));
                    return;
                }
            }

            if (!await userManager.IsInRoleAsync(user, Roles.Admin))
            {
                await userManager.AddToRoleAsync(user, Roles.Admin);
            }

            logger.LogInformation("Usuario Super asegurado: {Email}", email);
        }

        private static async Task<Guid> ResolveClinicIdAsync(
            MimaCareContext context,
            string? configuredClinicId)
        {
            if (Guid.TryParse(configuredClinicId, out var clinicId))
            {
                return clinicId;
            }

            // Por defecto se asocia a la clínica demo, si existe.
            var demoClinicId = await context.Users
                .Where(u => u.Email == "mimacare@gmail.com")
                .Select(u => u.ClinicId)
                .FirstOrDefaultAsync();

            if (demoClinicId != Guid.Empty)
            {
                return demoClinicId;
            }

            return await context.Clinics
                .Select(c => c.Id)
                .FirstOrDefaultAsync();
        }
    }
}
