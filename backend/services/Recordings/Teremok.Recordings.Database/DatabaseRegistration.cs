using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Teremok.Recordings.Core;
using Teremok.SharedDatabase;

namespace Teremok.Recordings.Database;

public static class DatabaseRegistration
{
    public static IServiceCollection AddRecordingsDatabase(this IServiceCollection services, IConfiguration configuration) {
        var connectionString = configuration.GetConnectionString("Database") ??
            throw new InvalidOperationException("Configure ConnectionStrings:Database.");
        services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
        services.AddScoped<IRecordingsRepository, RecordingsRepository>();
        services.AddPostgresOutbox();
        return services;
    }
}
