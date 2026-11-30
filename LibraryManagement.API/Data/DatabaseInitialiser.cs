using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.API.Data;

/// <summary>
/// Prepares the database when the app starts (not while building the host), so `dotnet ef` design-time
/// tooling never touches the database as a side effect.
/// <list type="bullet">
/// <item>Database:ApplyMigrations = true → runs pending EF migrations (use this once you have created migrations).</item>
/// <item>Database:AutoCreate = true → creates the schema straight from the model (handy for local development).</item>
/// </list>
/// </summary>
public class DatabaseInitialiser(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<DatabaseInitialiser> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var applyMigrations = configuration.GetValue<bool>("Database:ApplyMigrations");
        var autoCreate = configuration.GetValue<bool>("Database:AutoCreate");
        if (!applyMigrations && !autoCreate)
            return;

        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();

        if (applyMigrations)
            await db.Database.MigrateAsync(cancellationToken);
        else
            await db.Database.EnsureCreatedAsync(cancellationToken);

        await DbSeeder.SeedAsync(db, configuration, logger);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
