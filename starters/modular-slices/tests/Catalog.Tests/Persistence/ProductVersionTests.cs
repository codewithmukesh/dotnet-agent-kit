using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ModularSlices.Modules.Catalog;
using ModularSlices.Modules.Catalog.Features.Common;
using ModularSlices.Modules.Catalog.Features.CreateProduct;
using ModularSlices.Modules.Catalog.Persistence;

namespace ModularSlices.Catalog.Tests.Persistence;

/// <summary>IVersioned maps to a SQL Server rowversion: a write on a stale copy must lose, never overwrite.</summary>
public sealed class ProductVersionTests(ApiFixture fixture) : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task SaveChanges_Update_IncreasesVersion()
    {
        var id = await AddProductAsync();
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var product = await db.Products.SingleAsync(p => p.Id == id, Ct);
        var before = product.Version;

        product.Stock = 4;
        await db.SaveChangesAsync(Ct);

        Assert.True(product.Version > before);
    }

    [Fact]
    public async Task SaveChanges_StaleCopy_ThrowsConcurrencyException()
    {
        var id = await AddProductAsync();
        await using var first = fixture.Factory.Services.CreateAsyncScope();
        await using var second = fixture.Factory.Services.CreateAsyncScope();
        var winnerDb = first.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var loserDb = second.ServiceProvider.GetRequiredService<CatalogDbContext>();
        var winner = await winnerDb.Products.SingleAsync(p => p.Id == id, Ct);
        var loser = await loserDb.Products.SingleAsync(p => p.Id == id, Ct);
        winner.Stock = 4;
        await winnerDb.SaveChangesAsync(Ct);

        loser.Stock = 9;

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => loserDb.SaveChangesAsync(Ct));
    }

    private async Task<Guid> AddProductAsync()
    {
        using var admin = fixture.Factory.ClientFor("admin", CatalogPermissions.Manage);
        using var created = await admin.PostAsJsonAsync(CatalogApi.Products, new CreateProductRequest("Notebook", 5m, 3), Ct);
        return (await created.Content.ReadFromJsonAsync<ProductResponse>(Ct))!.Id;
    }
}
