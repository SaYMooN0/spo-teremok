using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Teremok.SharedDatabase;
using Teremok.TextWorkContent.Core.works;

namespace Teremok.TextWorkContent.Database;

public static class DatabaseRegistration
{
    public static IServiceCollection AddContentDatabase(this IServiceCollection services, IConfiguration config) {
        var connectionString = config.GetConnectionString("Database") ??
            throw new InvalidOperationException("Configure ConnectionStrings:Database.");
        services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
        services.AddScoped<IContentRepository, ContentRepository>();
        services.AddPostgresOutbox();
        return services;
    }
}
