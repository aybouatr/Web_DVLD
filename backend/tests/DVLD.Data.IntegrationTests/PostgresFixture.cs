using DVLD.Data.Context;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

namespace DVLD.Data.IntegrationTests;

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:16-alpine").Build();

    public DvldDbContext CreateContext() => new(new DbContextOptionsBuilder<DvldDbContext>()
        .UseNpgsql(_container.GetConnectionString()).Options);

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await using var connection = new NpgsqlConnection(_container.GetConnectionString());
        await connection.OpenAsync();
        var scriptsDirectory = Path.Combine(AppContext.BaseDirectory, "database");
        foreach (var scriptName in new[] { "init.sql", "seed.sql" })
        {
            var script = await File.ReadAllTextAsync(Path.Combine(scriptsDirectory, scriptName));
            await using var command = new NpgsqlCommand(script, connection);
            await command.ExecuteNonQueryAsync();
        }
    }

    public async Task DisposeAsync() => await _container.DisposeAsync();
}
