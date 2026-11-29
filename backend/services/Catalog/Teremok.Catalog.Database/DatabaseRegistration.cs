using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Teremok.Catalog.Core.works;
using Teremok.SharedDatabase;

namespace Teremok.Catalog.Database;

public static class DatabaseRegistration
{
    public static IServiceCollection AddCatalogDatabase(this IServiceCollection services, IConfiguration config) {
        var connectionString = config.GetConnectionString("Database") ??
            throw new InvalidOperationException("Configure ConnectionStrings:Database.");
        services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
        services.AddScoped<IWorksRepository, WorksRepository>();
        services.AddPostgresOutbox();
        return services;
    }
}
