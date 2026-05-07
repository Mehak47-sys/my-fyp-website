using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.Domain;
using MhkSurginova.Web.Models.Identity;

namespace MhkSurginova.Tests;

public sealed class MhkSurginovaWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"mhk-surginova-tests-{Guid.NewGuid():N}.db");
    private static readonly string[] HiddenProductSkus =
    [
        "OR-PLATE-001",
        "DE-FRC-151",
        "ENT-FRC-410",
        "GS-SHIELD-805",
        "VT-PLATE-880"
    ];

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configurationBuilder) =>
        {
            configurationBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = $"Data Source={_databasePath}",
                ["ConnectionStrings:SqliteConnection"] = $"Data Source={_databasePath}",
                ["Database:Provider"] = "Sqlite",
                ["Email:Enabled"] = "false",
                ["Validation:ThrowOnFailure"] = "false"
            });
        });
    }

    public async Task<Product> GetProductAsync(string routeKey = "Orthopedic")
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await dbContext.Products
            .Include(product => product.Category)
            .Where(product => !HiddenProductSkus.Contains(product.Sku))
            .OrderBy(product => product.Id)
            .FirstAsync(product => product.Category.RouteKey == routeKey);
    }

    public async Task<Product> GetFirstProductAsync()
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await dbContext.Products
            .Include(product => product.Category)
            .Where(product => !HiddenProductSkus.Contains(product.Sku))
            .OrderBy(product => product.Id)
            .FirstAsync();
    }

    public async Task<Order> GetLatestOrderAsync()
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await dbContext.Orders
            .Include(order => order.Items)
            .OrderByDescending(order => order.Id)
            .FirstAsync();
    }

    public async Task<int> GetAdminNotificationCountAsync(string? type = null)
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var query = dbContext.Notifications.Where(notification => notification.Audience == IdentitySeedData.AdminRole);
        if (!string.IsNullOrWhiteSpace(type))
        {
            query = query.Where(notification => notification.Type == type);
        }

        return await query.CountAsync();
    }

    public async Task<ApplicationUser?> FindUserByEmailAsync(string email)
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await dbContext.Users.SingleOrDefaultAsync(user => user.Email == email);
    }
}
