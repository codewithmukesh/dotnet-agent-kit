namespace ModularSlices.Modularity.Persistence;

public static class ModuleDbContextExtensions
{
    /// <summary>
    /// Registers a module context on the shared "app" database. Each module keeps its migration
    /// history in its own schema, so modules migrate independently.
    /// </summary>
    public static IServiceCollection AddModuleDbContext<TContext>(this IServiceCollection services)
        where TContext : ModuleDbContext
    {
        services.AddSingleton(new ModuleContext(typeof(TContext)));
        services.AddDbContext<TContext>((provider, options) =>
            options.UseModuleSqlServer<TContext>(provider.GetRequiredService<IConfiguration>().GetConnectionString("app")));
        return services;
    }

    /// <summary>
    /// SQL Server with the migration history table in the module's schema. Shared by the hosts and the
    /// design-time factories, so "dotnet ef" builds exactly the model the hosts run.
    /// </summary>
    public static DbContextOptionsBuilder UseModuleSqlServer<TContext>(this DbContextOptionsBuilder options, string? connectionString)
        where TContext : ModuleDbContext
    {
        ArgumentNullException.ThrowIfNull(options);
        var schema = ModuleDbContext.SchemaFor(typeof(TContext));
        return options.UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", schema));
    }
}
