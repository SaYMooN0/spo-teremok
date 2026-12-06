using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Teremok.Auth.Core.users;
using Teremok.Auth.Database.users;
using Teremok.SharedDatabase;

namespace Teremok.Auth.Database;

public static class DatabaseRegistration
{
    public static IServiceCollection AddAuthDatabase(this IServiceCollection services, IConfiguration config) {
        var connectionString = config.GetConnectionString("Database");
        if (string.IsNullOrWhiteSpace(connectionString)) {
            throw new InvalidOperationException("Configure ConnectionStrings:Database.");
        }
        services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
        services.AddScoped<IUsersRepository, UsersRepository>();
        services.AddSingleton<IEmailDeliveryRepository, EmailDeliveryRepository>();
        services.AddPostgresOutbox();
        return services;
    }
}
