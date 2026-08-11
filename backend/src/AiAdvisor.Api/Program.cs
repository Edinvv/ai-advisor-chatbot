using AiAdvisor.Application;
using AiAdvisor.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Fail fast if the API key is missing — catches misconfigured deployments immediately.
var openRouterApiKey = builder.Configuration["OPENROUTER_API_KEY"]
    ?? throw new InvalidOperationException(
        "OPENROUTER_API_KEY is not set. Add it to your .env file or environment.");

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

// Application layer — MediatR handlers
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(AiAdvisor.Application.AssemblyMarker).Assembly));

// Infrastructure layer — DbContext, repositories, LlmService, tools
builder.Services.AddInfrastructure(builder.Configuration, openRouterApiKey);

var app = builder.Build();

// Apply any pending EF Core migrations and seed data on startup.
await app.Services.InitializeDatabaseAsync();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.UseCors();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Expose Program for WebApplicationFactory in integration tests.
public partial class Program;
