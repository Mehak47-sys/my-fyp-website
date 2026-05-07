using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.ViewModels;

namespace MhkSurginova.Web.Services;

public sealed class NavigationService(AppDbContext dbContext, ICartService cartService) : INavigationService
{
    public async Task<PublicNavigationViewModel> GetPublicNavigationAsync(
        ClaimsPrincipal user,
        string currentPath,
        CancellationToken cancellationToken = default)
    {
        var categories = await dbContext.Categories
            .Include(category => category.Products)
            .OrderBy(category => category.DisplayOrder)
            .ToListAsync(cancellationToken);

        // === NAVBAR_LINKS ===
        var mainLinks = new[]
        {
            new HeaderLinkViewModel("Home", "/", IsActive(currentPath, "/")),
            new HeaderLinkViewModel("Categories", "/Categories", currentPath.StartsWith("/Categories", StringComparison.OrdinalIgnoreCase)),
            new HeaderLinkViewModel("Products", "/Products", IsActive(currentPath, "/Products") || IsActive(currentPath, "/Product")),
            new HeaderLinkViewModel("Contact", "/Contact", currentPath.StartsWith("/Contact", StringComparison.OrdinalIgnoreCase) || currentPath.StartsWith("/Home/Support", StringComparison.OrdinalIgnoreCase))
        };

        var footerLinks = new[]
        {
            new HeaderLinkViewModel("Track Order", "/Order/Tracking", currentPath.StartsWith("/Order/Tracking", StringComparison.OrdinalIgnoreCase)),
            new HeaderLinkViewModel("My Orders", "/Account/Orders", currentPath.StartsWith("/Account/Orders", StringComparison.OrdinalIgnoreCase)),
            new HeaderLinkViewModel("Support", "/Home/Support", currentPath.StartsWith("/Home/Support", StringComparison.OrdinalIgnoreCase))
        };

        var isAuthenticated = user.Identity?.IsAuthenticated == true;
        var isAdmin = user.IsInRole(IdentitySeedData.AdminRole);
        var isCustomer = user.IsInRole(IdentitySeedData.CustomerRole);

        // === AUTH_SECTION ===
        return new PublicNavigationViewModel
        {
            MainLinks = mainLinks,
            Categories = categories.Select(category => new CategorySummaryViewModel(
                category.Id,
                category.RouteKey,
                category.Name,
                category.Headline,
                category.Summary,
                category.ImageUrl,
                category.AccentIcon,
                category.Products.Count)).ToArray(),
            FooterLinks = footerLinks,
            CartCount = await cartService.GetCountAsync(cancellationToken),
            IsAuthenticated = isAuthenticated,
            AccountLabel = isAuthenticated
                ? (isAdmin && !isCustomer ? "Admin Panel" : "Dashboard")
                : "Login",
            AccountPath = isAuthenticated
                ? (isAdmin && !isCustomer ? "/Admin/Dashboard" : "/User/Dashboard")
                : "/Account/Login",
            SecondaryAccountLabel = isAuthenticated ? "Logout" : "Register",
            SecondaryAccountPath = isAuthenticated
                ? "/Account/Logout"
                : "/Account/Register"
        };
    }

    public IReadOnlyList<AdminNavigationItemViewModel> GetAdminNavigation(string currentPath) =>
        new[]
        {
            CreateAdminItem("Dashboard", "/admin", "dashboard", currentPath),
            CreateAdminItem("Hero Icons", "/admin/hero-icons", "share", currentPath),
            CreateAdminItem("Products", "/admin/products", "inventory_2", currentPath),
            CreateAdminItem("Categories", "/admin/categories", "category", currentPath),
            CreateAdminItem("Orders", "/admin/orders", "shopping_cart", currentPath),
            CreateAdminItem("Returns", "/admin/returns", "assignment_return", currentPath),
            CreateAdminItem("Stock Manage", "/admin/inventory", "warehouse", currentPath),
            CreateAdminItem("Product Purchase", "/admin/procurement", "partner_exchange", currentPath),
            CreateAdminItem("Instruments Clean", "/admin/sterilization", "biotech", currentPath),
            CreateAdminItem("DC Order Management", "/admin/logistics", "local_shipping", currentPath),
            CreateAdminItem("Profit / Loss", "/admin/analytics", "analytics", currentPath),
            CreateAdminItem("Notifications", "/admin/notifications", "notifications", currentPath),
            CreateAdminItem("Payment Settings", "/admin/settings/payment", "payments", currentPath),
            CreateAdminItem("SEO Settings", "/admin/seo-settings", "travel_explore", currentPath),
            CreateAdminItem("Profile", "/admin/profile", "person", currentPath)
        };

    public async Task<PageMapViewModel> GetPageMapAsync(CancellationToken cancellationToken = default)
    {
        var categories = await dbContext.Categories
            .OrderBy(category => category.DisplayOrder)
            .Select(category => new PageMapEntryViewModel(
                category.Name,
                $"/Categories/{category.RouteKey}",
                "Public",
                "Category listing page sourced from exported category templates."))
            .ToArrayAsync(cancellationToken);

        var products = await dbContext.Products
            .OrderBy(product => product.Name)
            .Select(product => new PageMapEntryViewModel(
                product.Name,
                $"/Products/{product.Slug}",
                "Public",
                "Dynamic product detail route consolidated from static product pages."))
            .ToArrayAsync(cancellationToken);

        var orderDetails = await dbContext.Orders
            .OrderByDescending(order => order.Id)
            .Select(order => new PageMapEntryViewModel(
                order.OrderNumber,
                $"/admin/orders/{order.Id}",
                "Admin",
                "Admin order detail route with live fulfillment timeline and status actions."))
            .ToArrayAsync(cancellationToken);

        return new PageMapViewModel
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Sections = new[]
            {
                new PageMapSectionViewModel("Public Website", new[]
                {
                    new PageMapEntryViewModel("Home", "/", "Public", "Primary entry point."),
                    new PageMapEntryViewModel("Categories", "/Categories", "Public", "Category overview page."),
                    new PageMapEntryViewModel("Products", "/Products", "Public", "Catalog with search, filter, sort, and pagination."),
                    new PageMapEntryViewModel("Cart", "/Cart", "Public", "Live shopping cart."),
                    new PageMapEntryViewModel("Checkout", "/Checkout", "Public", "Authenticated checkout flow."),
                    new PageMapEntryViewModel("Login", "/Account/Login", "Public", "Unified authentication for admin and customer accounts."),
                    new PageMapEntryViewModel("Register", "/Account/Register", "Public", "Customer registration."),
                    new PageMapEntryViewModel("Dashboard", "/User/Dashboard", "Public", "Customer account dashboard."),
                    new PageMapEntryViewModel("My Orders", "/Account/Orders", "Public", "Customer order history."),
                    new PageMapEntryViewModel("Track Order", "/Order/Tracking", "Public", "Order lookup and tracking."),
                    new PageMapEntryViewModel("Reviews", "/Products/{slug}#reviews", "Public", "Approved reviews appear on the dynamic product detail system."),
                    new PageMapEntryViewModel("Contact", "/Contact", "Public", "Customer support and inquiry page.")
                }.Concat(categories).Concat(products).ToArray()),
                new PageMapSectionViewModel("Admin Area", new[]
                {
                    new PageMapEntryViewModel("Dashboard", "/Admin/Dashboard", "Admin", "Admin landing page."),
                    new PageMapEntryViewModel("Products", "/admin/products", "Admin", "Product CRUD module."),
                    new PageMapEntryViewModel("Product Editor", "/admin/products/edit", "Admin", "Create and edit product records."),
                    new PageMapEntryViewModel("Categories", "/admin/categories", "Admin", "Category CRUD module."),
                    new PageMapEntryViewModel("Orders", "/admin/orders", "Admin", "Orders and order detail management."),
                    new PageMapEntryViewModel("Returns", "/admin/returns", "Admin", "Returns and refunds queue."),
                    new PageMapEntryViewModel("Stock Manage", "/admin/inventory", "Admin", "Stock and lead-time management."),
                    new PageMapEntryViewModel("Product Purchase", "/admin/procurement", "Admin", "Product purchase operations page."),
                    new PageMapEntryViewModel("Instruments Clean", "/admin/sterilization", "Admin", "Instruments clean operations page."),
                    new PageMapEntryViewModel("DC Order Management", "/admin/logistics", "Admin", "DC order management operations page."),
                    new PageMapEntryViewModel("Profit / Loss", "/admin/analytics", "Admin", "Operational analytics module."),
                    new PageMapEntryViewModel("Notifications", "/admin/notifications", "Admin", "Admin alerts and review moderation."),
                    new PageMapEntryViewModel("Payment Settings", "/admin/settings/payment", "Admin", "Checkout payment instructions management."),
                    new PageMapEntryViewModel("SEO Settings", "/admin/seo-settings", "Admin", "Page and product metadata management."),
                    new PageMapEntryViewModel("Profile", "/admin/profile", "Admin", "Admin profile/settings page.")
                }.Concat(orderDetails).ToArray()),
                new PageMapSectionViewModel("System", new[]
                {
                    new PageMapEntryViewModel("Page Map", "/system/page-map", "System", "Internal route map."),
                    new PageMapEntryViewModel("Validation", "/system/validation", "System", "Internal validation summary.")
                })
            }
        };
    }

    private static AdminNavigationItemViewModel CreateAdminItem(string label, string path, string icon, string currentPath) =>
        new(label, path, icon, IsActive(currentPath, path));

    private static bool IsActive(string currentPath, string path) =>
        currentPath.Equals(path, StringComparison.OrdinalIgnoreCase)
        || (path != "/" && currentPath.StartsWith(path, StringComparison.OrdinalIgnoreCase));
}
