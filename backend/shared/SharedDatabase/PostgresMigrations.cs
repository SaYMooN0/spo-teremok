using System.Reflection;
using Dapper;
using DbUp;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Teremok.SharedDatabase;

public static class PostgresMigrations
{
    public static async Task Start(IServiceProvider services, Assembly serviceDatabaseAssembly) {
        var database = services.GetRequiredService<NpgsqlDataSource>();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        await using var connection = await database.OpenConnectionAsync(timeout.Token);
        const long lockId = 81742210691;
        await connection.ExecuteAsync(new CommandDefinition(
            "SELECT pg_advisory_lock(@lockId)", new { lockId }, cancellationToken: timeout.Token));
        try {
            var result = DeployChanges.To.PostgresqlDatabase(database.ConnectionString)
                .WithScriptsEmbeddedInAssemblies([typeof(PostgresMigrations).Assembly, serviceDatabaseAssembly],
                    name => name.EndsWith(".sql", StringComparison.Ordinal))
                .WithTransactionPerScript()
                .Build()
                .PerformUpgrade();
            if (!result.Successful) {
                throw new InvalidOperationException("Database migration failed.", result.Error);
            }
        }
        finally {
            await connection.ExecuteAsync("SELECT pg_advisory_unlock(@lockId)", new { lockId });
        }
    }
}
