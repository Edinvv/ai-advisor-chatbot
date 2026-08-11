using AiAdvisor.Application.Common.Interfaces;
using AiAdvisor.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AiAdvisor.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        string openRouterApiKey)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? "Data Source=advisor.db";

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite(connectionString));

        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        // LlmService, repositories, and tool registrations go here in later tasks.

        return services;
    }

    /// <summary>
    /// Applies pending EF Core migrations and seeds initial data.
    /// Called once at startup from Program.cs — keeps EF Core out of the Api project.
    /// </summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }
}
