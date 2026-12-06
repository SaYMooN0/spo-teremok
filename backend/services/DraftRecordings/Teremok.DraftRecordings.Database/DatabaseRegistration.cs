using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Teremok.DraftRecordings.Core;
using Teremok.SharedDatabase;

namespace Teremok.DraftRecordings.Database;

public static class DatabaseRegistration
{
    public static IServiceCollection AddDraftDatabase(this IServiceCollection services, IConfiguration config) {
        var connectionString = config.GetConnectionString("Database") ??
            throw new InvalidOperationException("Configure ConnectionStrings:Database.");
        services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
        services.AddScoped<IDraftsRepository, DraftsRepository>();
        services.AddPostgresOutbox();
        return services;
    }
}
