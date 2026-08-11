using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AiAdvisor.Infrastructure.Persistence;

/// <summary>
/// Used only by EF Core CLI tools (dotnet ef migrations add, dotnet ef database update).
/// Never instantiated at runtime — Production uses the DbContext registered in DI.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=design-time.db")
            .Options;

        return new AppDbContext(options);
    }
}
