using AiAdvisor.Application.Common.Interfaces;
using AiAdvisor.Infrastructure.LLM;
using AiAdvisor.Infrastructure.LLM.Tools;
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

        // LLM settings — singleton because they never change at runtime
        services.AddSingleton(new LlmSettings
        {
            ApiKey = openRouterApiKey,
            BaseUrl = configuration["OpenRouter:BaseUrl"] ?? "https://openrouter.ai/api/v1",
            ChatModel = configuration["OpenRouter:ChatModel"] ?? "anthropic/claude-sonnet-4-5",
            SummaryModel = configuration["OpenRouter:SummaryModel"] ?? "anthropic/claude-haiku-4-5",
        });

        // Typed clients — .NET manages HttpClient lifetime and connection pooling
        services.AddHttpClient<WeatherTool>();
        services.AddHttpClient<ExchangeRateTool>();

        // Static lookup — no HTTP client needed
        services.AddScoped<VisaTool>();

        // Needs IAppDbContext to upsert the TripPlan row
        services.AddScoped<TripPlanTool>();

        // Scoped so it gets a fresh IAppDbContext (EF Core DbContext) per request
        services.AddScoped<ILlmService, LlmService>();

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
