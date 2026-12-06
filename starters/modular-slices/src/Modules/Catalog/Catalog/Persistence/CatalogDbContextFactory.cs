using Microsoft.EntityFrameworkCore.Design;

namespace ModularSlices.Modules.Catalog.Persistence;

/// <summary>
/// Used only by "dotnet ef migrations add" at design time. The connection string is never opened;
/// the hosts read the real one from the "app" connection string.
/// </summary>
internal sealed class CatalogDbContextFactory : IDesignTimeDbContextFactory<CatalogDbContext>
{
    public CatalogDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<CatalogDbContext>();
        options.UseModuleSqlServer<CatalogDbContext>("Server=localhost;Database=design_time");
        return new(options.Options);
    }
}
