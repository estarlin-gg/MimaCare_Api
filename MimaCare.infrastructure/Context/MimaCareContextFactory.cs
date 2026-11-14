using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MimaCare.Infrastructure.Context
{
    /// <summary>
    /// Permite generar/aplicar migraciones con "dotnet ef" sin arrancar la API.
    /// Usa ConnectionStrings__DefaultConnection si está definida; en su defecto,
    /// apunta al PostgreSQL local de desarrollo.
    /// </summary>
    public class MimaCareContextFactory : IDesignTimeDbContextFactory<MimaCareContext>
    {
        private const string LocalConnection =
            "Host=localhost;Port=5432;Database=MimaCare;Username=postgres;Password=1234";

        public MimaCareContext CreateDbContext(string[] args)
        {
            var connectionString =
                Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
                ?? Environment.GetEnvironmentVariable("SUPABASE_DB_CONNECTION")
                ?? LocalConnection;

            var options = new DbContextOptionsBuilder<MimaCareContext>()
                .UseNpgsql(connectionString)
                .Options;

            return new MimaCareContext(options);
        }
    }
}
