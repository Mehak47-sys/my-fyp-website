using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.Domain;
using MhkSurginova.Web.Models.ViewModels;

namespace MhkSurginova.Web.Services;

public sealed class SeoService(AppDbContext dbContext) : ISeoService
{
    public string ResolvePageKey(HttpContext httpContext, ViewDataDictionary viewData)
    {
        if (viewData["SeoPageKey"] is string explicitPageKey && !string.IsNullOrWhiteSpace(explicitPageKey))
        {
            return explicitPageKey.Trim();
        }

        var path = httpContext.Request.Path.Value?.TrimEnd('/') ?? string.Empty;
        if (string.IsNullOrWhiteSpace(path))
        {
            return "Home";
        }

        if (path.Equals("/", StringComparison.OrdinalIgnoreCase) ||
            path.Equals("/Home", StringComparison.OrdinalIgnoreCase) ||
            path.Equals("/Home/Index", StringComparison.OrdinalIgnoreCase))
        {
            return "Home";
        }

        if (path.Equals("/Products", StringComparison.OrdinalIgnoreCase))
        {
            return "Products";
        }

        if (path.Equals("/Categories", StringComparison.OrdinalIgnoreCase))
        {
            return "Categories";
        }

        if (path.StartsWith("/Categories/", StringComparison.OrdinalIgnoreCase))
        {
            var routeKey = path["/Categories/".Length..].Trim('/');
            return string.IsNullOrWhiteSpace(routeKey) ? "Categories" : $"Category_{routeKey}";
        }

        if (path.Equals("/Cart", StringComparison.OrdinalIgnoreCase))
        {
            return "Cart";
        }

        if (path.Equals("/Checkout", StringComparison.OrdinalIgnoreCase))
        {
            return "Checkout";
        }

        if (path.StartsWith("/Order/Tracking", StringComparison.OrdinalIgnoreCase))
        {
            return "TrackOrder";
        }

        if (path.StartsWith("/Account/Orders", StringComparison.OrdinalIgnoreCase))
        {
            return "MyOrders";
        }

        if (path.StartsWith("/User/Dashboard", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/Account/Dashboard", StringComparison.OrdinalIgnoreCase))
        {
            return "Dashboard";
        }

        if (path.Equals("/Contact", StringComparison.OrdinalIgnoreCase) ||
            path.Equals("/Home/Support", StringComparison.OrdinalIgnoreCase))
        {
            return "Contact";
        }

        return path.Trim('/').Replace('/', '_');
    }

    public Task<SeoSetting?> GetByPageKeyAsync(string? pageKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(pageKey))
        {
            return Task.FromResult<SeoSetting?>(null);
        }

        var normalizedPageKey = pageKey.Trim();
        return dbContext.SeoSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(setting => setting.PageKey == normalizedPageKey, cancellationToken);
    }

    public async Task<SeoSettingsViewModel> GetAdminViewAsync(
        string? selectedPageKey = null,
        AdminSeoSettingInputModel? input = null,
        CancellationToken cancellationToken = default)
    {
        var pageOptions = await BuildPageOptionsAsync(cancellationToken);
        var settings = await dbContext.SeoSettings
            .AsNoTracking()
            .OrderBy(setting => setting.PageKey)
            .Select(setting => new SeoSettingRowViewModel(
                setting.Id,
                setting.PageKey,
                setting.MetaTitle,
                setting.MetaDescription,
                setting.MetaKeywords,
                setting.CreatedAt))
            .ToArrayAsync(cancellationToken);

        input ??= await BuildInputAsync(selectedPageKey, cancellationToken);

        return new SeoSettingsViewModel
        {
            Input = input,
            PageOptions = pageOptions,
            Settings = settings
        };
    }

    public async Task SaveAsync(AdminSeoSettingInputModel input, CancellationToken cancellationToken = default)
    {
        var pageKey = Normalize(input.PageKey);
        if (string.IsNullOrWhiteSpace(pageKey))
        {
            return;
        }

        var setting = await dbContext.SeoSettings
            .FirstOrDefaultAsync(existingSetting => existingSetting.PageKey == pageKey, cancellationToken);

        if (setting is null)
        {
            setting = new SeoSetting
            {
                PageKey = pageKey,
                CreatedAt = DateTime.UtcNow
            };
            dbContext.SeoSettings.Add(setting);
        }

        setting.MetaTitle = Normalize(input.MetaTitle);
        setting.MetaDescription = Normalize(input.MetaDescription);
        setting.MetaKeywords = Normalize(input.MetaKeywords);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            dbContext.ChangeTracker.Clear();

            var existingSetting = await dbContext.SeoSettings
                .FirstOrDefaultAsync(existing => existing.PageKey == pageKey, cancellationToken);

            if (existingSetting is null)
            {
                return;
            }

            existingSetting.MetaTitle = Normalize(input.MetaTitle);
            existingSetting.MetaDescription = Normalize(input.MetaDescription);
            existingSetting.MetaKeywords = Normalize(input.MetaKeywords);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<AdminSeoSettingInputModel> BuildInputAsync(string? selectedPageKey, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(selectedPageKey))
        {
            return new AdminSeoSettingInputModel();
        }

        var pageKey = selectedPageKey.Trim();
        var setting = await dbContext.SeoSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(existingSetting => existingSetting.PageKey == pageKey, cancellationToken);

        return new AdminSeoSettingInputModel
        {
            PageKey = pageKey,
            MetaTitle = setting?.MetaTitle ?? string.Empty,
            MetaDescription = setting?.MetaDescription ?? string.Empty,
            MetaKeywords = setting?.MetaKeywords ?? string.Empty
        };
    }

    private async Task<IReadOnlyList<SeoPageOptionViewModel>> BuildPageOptionsAsync(CancellationToken cancellationToken)
    {
        var staticPages = new[]
        {
            new SeoPageOptionViewModel("Home", "Home"),
            new SeoPageOptionViewModel("Products", "Products"),
            new SeoPageOptionViewModel("Categories", "Categories"),
            new SeoPageOptionViewModel("Cart", "Cart"),
            new SeoPageOptionViewModel("Checkout", "Checkout"),
            new SeoPageOptionViewModel("TrackOrder", "Track Order"),
            new SeoPageOptionViewModel("MyOrders", "My Orders"),
            new SeoPageOptionViewModel("Dashboard", "Customer Dashboard"),
            new SeoPageOptionViewModel("Contact", "Contact")
        };

        var categoryPages = await dbContext.Categories
            .AsNoTracking()
            .OrderBy(category => category.DisplayOrder)
            .Select(category => new SeoPageOptionViewModel($"Category_{category.RouteKey}", $"Category: {category.Name}"))
            .ToArrayAsync(cancellationToken);

        var productPages = await dbContext.Products
            .AsNoTracking()
            .Where(product => !AdminProductDisplayFilter.HiddenProductSkus.Contains(product.Sku))
            .OrderBy(product => product.Name)
            .Select(product => new SeoPageOptionViewModel($"Product_{product.Id}", $"Product: {product.Name}"))
            .ToArrayAsync(cancellationToken);

        return staticPages.Concat(categoryPages).Concat(productPages).ToArray();
    }

    private static string Normalize(string? value) => value?.Trim() ?? string.Empty;
}
