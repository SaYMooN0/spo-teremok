using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Teremok.Auth.Core.users;
using Teremok.Auth.Database.users;

namespace Teremok.Auth.Database;

public static class DatabaseRegistration
{
    public static IServiceCollection AddAuthDatabase(this IServiceCollection services, IConfiguration config) {
        services.AddSingleton(_ => NpgsqlDataSource.Create(config.GetConnectionString("Database") ??
            throw new InvalidOperationException("Configure ConnectionStrings:Database.")));
        services.AddScoped<IUsersRepository, UsersRepository>();
        return services;
    }
}
