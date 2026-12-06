using System.Data.Common;
using System.Reflection;
using Dapper;
using DbUp;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Teremok.SharedDatabase;

public static class PostgresMigrations
{
    public static async Task<bool> Start(IServiceProvider services, Assembly serviceDatabaseAssembly) {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(PostgresMigrations));
        try {
            var applied = await Apply(services, serviceDatabaseAssembly);
            logger.LogInformation("[{LogKind}] Database migrations complete, {MigrationCount} scripts applied",
                "infrastructure", applied);
            return true;
        }
        catch (Exception exception) {
            var cause = exception.GetBaseException();
            logger.LogCritical("[{LogKind}] Database migration failed ({ErrorType}), SQL state {SqlState}",
                "infrastructure", cause.GetType().Name, (cause as DbException)?.SqlState);
            return false;
        }
    }

    private static async Task<int> Apply(IServiceProvider services, Assembly serviceDatabaseAssembly) {
        var database = services.GetRequiredService<NpgsqlDataSource>();
        var connectionString = services.GetRequiredService<IConfiguration>().GetConnectionString("Database") ??
            throw new InvalidOperationException("Configure ConnectionStrings:Database.");
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        await using var connection = await database.OpenConnectionAsync(timeout.Token);
        const long lockId = 81742210691;
        await connection.ExecuteAsync(new CommandDefinition(
            "SELECT pg_advisory_lock(@lockId)", new { lockId }, cancellationToken: timeout.Token));
        try {
            // DbUp opens its own connection and needs the credentials from configuration.
            var result = DeployChanges.To.PostgresqlDatabase(connectionString)
                .WithScriptsEmbeddedInAssemblies([typeof(PostgresMigrations).Assembly, serviceDatabaseAssembly],
                    name => name.EndsWith(".sql", StringComparison.Ordinal))
                .WithTransactionPerScript()
                .Build()
                .PerformUpgrade();
            if (!result.Successful) {
                throw new InvalidOperationException("Database migration failed.", result.Error);
            }
            return result.Scripts.Count();
        }
        finally {
            await connection.ExecuteAsync("SELECT pg_advisory_unlock(@lockId)", new { lockId });
        }
    }
}
