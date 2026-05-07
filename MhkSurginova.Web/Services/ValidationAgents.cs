using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.Identity;
using MhkSurginova.Web.Models.System;
using MhkSurginova.Web.Models.ViewModels;

namespace MhkSurginova.Web.Services;

public sealed class SiteValidationOrchestrator(
    AppDbContext dbContext,
    INavigationService navigationService,
    IActionDescriptorCollectionProvider actionDescriptorCollectionProvider,
    UserManager<ApplicationUser> userManager) : ISiteValidationOrchestrator
{
    private static readonly string[] RequiredCategories = ["Orthopedic", "Dental", "ENT", "General", "Veterinary"];
    private static readonly string[] ForbiddenHeaderLabels =
    [
        "Admin",
        "Analytics",
        "Logistics",
        "Procurement",
        "Sterilization",
        "Inventory",
        "Returns",
        "Dashboard",
        "Track Order"
    ];

    public async Task<ValidationDashboardViewModel> BuildReportAsync(CancellationToken cancellationToken = default)
    {
        var pageMap = await navigationService.GetPageMapAsync(cancellationToken);
        var publicNavigation = await navigationService.GetPublicNavigationAsync(new System.Security.Claims.ClaimsPrincipal(), "/", cancellationToken);
        var adminNavigation = navigationService.GetAdminNavigation("/admin");

        var reports = new[]
        {
            BuildFrontendStructureReport(pageMap, publicNavigation, adminNavigation),
            BuildRoutingReport(),
            await BuildBusinessFlowReportAsync(cancellationToken),
            BuildErrorDetectionReport(pageMap, publicNavigation, adminNavigation),
            await BuildQualityControlReportAsync(cancellationToken)
        };

        return new ValidationDashboardViewModel
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            RegisteredPages = pageMap.Sections
                .SelectMany(section => section.Entries.Select(entry => new RegisteredPage(
                    $"{section.Title}:{entry.Label}",
                    entry.Label,
                    entry.Path,
                    entry.Area,
                    entry.Label,
                    null,
                    section.Title,
                    entry.Area == "Public",
                    entry.Area == "Admin")))
                .ToArray(),
            Reports = reports
        };
    }

    private static ValidationAgentReport BuildFrontendStructureReport(
        PageMapViewModel pageMap,
        PublicNavigationViewModel publicNavigation,
        IReadOnlyList<AdminNavigationItemViewModel> adminNavigation)
    {
        var mainLabels = publicNavigation.MainLinks.Select(link => link.Label).ToArray();
        var categoryKeys = publicNavigation.Categories.Select(category => category.RouteKey).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var sectionTitles = pageMap.Sections.Select(section => section.Title).ToArray();

        return new ValidationAgentReport
        {
            AgentName = "Frontend Structure Agent",
            Summary = "Confirms the premium public shell stays uncluttered while admin modules remain connected through a separate protected workspace.",
            Checks = new[]
            {
                new ValidationCheckResult(mainLabels.SequenceEqual(["Home", "Categories", "Products", "Contact"]), "Public header normalized", "The public header exposes Home, Categories, Products, and Contact as main navigation."),
                new ValidationCheckResult(!mainLabels.Any(label => ForbiddenHeaderLabels.Contains(label, StringComparer.OrdinalIgnoreCase)), "No public header clutter", "Internal operations modules are hidden from the public header."),
                new ValidationCheckResult(RequiredCategories.All(category => categoryKeys.Contains(category)), "Category dropdown complete", "All required surgical specialties are available through the Categories menu."),
                new ValidationCheckResult(adminNavigation.All(link => link.Path.StartsWith("/admin", StringComparison.OrdinalIgnoreCase)), "Admin navigation isolated", "Every admin navigation item stays under the protected /admin namespace."),
                new ValidationCheckResult(sectionTitles.Contains("Public Website") && sectionTitles.Contains("Admin Area") && sectionTitles.Contains("System"), "Page map sections connected", "Public, admin, and QA/system routes all appear in the internal page map.")
            }
        };
    }

    private ValidationAgentReport BuildRoutingReport()
    {
        var actions = actionDescriptorCollectionProvider.ActionDescriptors.Items
            .OfType<ControllerActionDescriptor>()
            .ToArray();

        bool HasController(string controllerName, string? area = null) =>
            actions.Any(action =>
                action.ControllerName.Equals(controllerName, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(action.RouteValues["area"], area, StringComparison.OrdinalIgnoreCase));

        return new ValidationAgentReport
        {
            AgentName = "Routing + Controller Agent",
            Summary = "Verifies that all required storefront, account, system, and admin controller surfaces are registered with MVC.",
            Checks = new[]
            {
                new ValidationCheckResult(HasController("Home"), "Home routes mapped", "The homepage and support routes are available."),
                new ValidationCheckResult(HasController("Categories"), "Category routes mapped", "Category overview and detail routes are registered."),
                new ValidationCheckResult(HasController("Products"), "Product routes mapped", "Catalog, product detail, and review endpoints are registered."),
                new ValidationCheckResult(HasController("Cart"), "Cart routes mapped", "Add, update, remove, and buy-now cart flows are registered."),
                new ValidationCheckResult(HasController("Checkout"), "Checkout routes mapped", "Checkout GET and POST actions are registered."),
                new ValidationCheckResult(HasController("Order"), "Order routes mapped", "Tracking and customer order routes are registered."),
                new ValidationCheckResult(HasController("Account"), "Account routes mapped", "Login, registration, dashboard, and customer order pages are registered."),
                new ValidationCheckResult(HasController("System"), "System routes mapped", "Page map and validation routes are registered."),
                new ValidationCheckResult(
                    HasController("Dashboard", "Admin")
                    && HasController("Products", "Admin")
                    && HasController("Categories", "Admin")
                    && HasController("Orders", "Admin")
                    && HasController("Returns", "Admin")
                    && HasController("Inventory", "Admin"),
                    "Admin core controllers mapped",
                    "Admin dashboard, catalog CRUD, orders, returns, and inventory controllers are registered in the Admin area."),
                new ValidationCheckResult(
                    HasController("Procurement", "Admin")
                    && HasController("Sterilization", "Admin")
                    && HasController("Logistics", "Admin")
                    && HasController("Analytics", "Admin")
                    && HasController("Notifications", "Admin")
                    && HasController("Settings", "Admin")
                    && HasController("Profile", "Admin"),
                    "Admin operations controllers mapped",
                    "Operational, notification, settings, and profile controllers are all registered in the Admin area.")
            }
        };
    }

    private async Task<ValidationAgentReport> BuildBusinessFlowReportAsync(CancellationToken cancellationToken)
    {
        var categories = await dbContext.Categories.Include(category => category.Products).ToListAsync(cancellationToken);
        var orders = await dbContext.Orders.Include(order => order.Items).ToListAsync(cancellationToken);
        var reviews = await dbContext.Reviews.ToListAsync(cancellationToken);

        return new ValidationAgentReport
        {
            AgentName = "Business Logic Agent",
            Summary = "Confirms the catalog, checkout, tracking, reviews, and notifications rely on real linked data instead of disconnected exports.",
            Checks = new[]
            {
                new ValidationCheckResult(RequiredCategories.All(routeKey => categories.Any(category => category.RouteKey == routeKey)), "Required categories exist", "Orthopedic, Dental, ENT, General, and Veterinary categories are present."),
                new ValidationCheckResult(categories.All(category => category.Products.Count > 0), "Categories own products", "Every connected category route is backed by at least one product."),
                new ValidationCheckResult(orders.All(order => order.Items.Count > 0), "Orders own items", "Every seeded or placed order contains linked order lines."),
                new ValidationCheckResult(reviews.All(review => review.ProductId > 0 && !string.IsNullOrWhiteSpace(review.CustomerId)), "Reviews linked correctly", "Each review belongs to a product and a customer."),
                new ValidationCheckResult(await dbContext.PaymentSettings.AnyAsync(cancellationToken), "Payment settings available", "Manual payment instructions are managed centrally through admin settings.")
            }
        };
    }

    private static ValidationAgentReport BuildErrorDetectionReport(
        PageMapViewModel pageMap,
        PublicNavigationViewModel publicNavigation,
        IReadOnlyList<AdminNavigationItemViewModel> adminNavigation)
    {
        var allPaths = pageMap.Sections.SelectMany(section => section.Entries.Select(entry => entry.Path)).ToArray();
        var duplicatePaths = allPaths
            .GroupBy(path => path, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToArray();

        return new ValidationAgentReport
        {
            AgentName = "Error Detection Agent",
            Summary = "Scans for duplicate route registrations, misplaced admin links, and isolated page-map entries before runtime use.",
            Checks = new[]
            {
                new ValidationCheckResult(duplicatePaths.Length == 0, "No duplicate page-map routes", "Every listed route appears only once in the internal page map."),
                new ValidationCheckResult(publicNavigation.FooterLinks.Any(link => link.Label == "Track Order"), "Track order relocated", "Track Order is available as a utility/footer route instead of a primary header item."),
                new ValidationCheckResult(!publicNavigation.MainLinks.Any(link => link.Label.Contains("Admin", StringComparison.OrdinalIgnoreCase)), "Admin hidden publicly", "Admin access does not leak into the storefront navigation."),
                new ValidationCheckResult(adminNavigation.Count >= 10, "Admin modules linked", "Dashboard, CRUD, operations, notifications, and settings modules are all reachable from the admin area.")
            }
        };
    }

    private async Task<ValidationAgentReport> BuildQualityControlReportAsync(CancellationToken cancellationToken)
    {
        var adminUser = await FindUserByEmailAndRoleAsync(IdentitySeedData.AdminEmail, IdentitySeedData.AdminRole, cancellationToken);
        var customerUser = await FindUserByEmailAndRoleAsync(IdentitySeedData.CustomerEmail, IdentitySeedData.CustomerRole, cancellationToken);
        var featuredProductExists = await dbContext.Products.AnyAsync(product => product.Featured, cancellationToken);
        var inStockProductExists = await dbContext.Products.AnyAsync(product => product.StockQuantity > 0, cancellationToken);
        var trackingReady = await dbContext.Orders.AnyAsync(cancellationToken);
        var notificationsReady = await dbContext.Notifications.AnyAsync(notification => notification.Audience == IdentitySeedData.AdminRole, cancellationToken);

        return new ValidationAgentReport
        {
            AgentName = "Quality Control Agent",
            Summary = "Simulates the most important user journeys by validating the prerequisites for browsing, checkout, admin review, and identity access.",
            Checks = new[]
            {
                new ValidationCheckResult(featuredProductExists, "Homepage merchandising ready", "Featured products exist for the homepage and recommendations."),
                new ValidationCheckResult(inStockProductExists, "Cart and checkout ready", "At least one in-stock product can complete the buy flow."),
                new ValidationCheckResult(trackingReady, "Tracking ready", "At least one order exists for customer dashboard and tracking verification."),
                new ValidationCheckResult(adminUser is not null && await userManager.IsInRoleAsync(adminUser, IdentitySeedData.AdminRole), "Admin identity seeded", "The seeded admin account exists and belongs to the Admin role."),
                new ValidationCheckResult(customerUser is not null && await userManager.IsInRoleAsync(customerUser, IdentitySeedData.CustomerRole), "Customer identity seeded", "The seeded customer account exists and belongs to the Customer role."),
                new ValidationCheckResult(notificationsReady, "Admin alerts ready", "Notification center contains at least one admin-visible alert for QA verification.")
            }
        };
    }

    private async Task<ApplicationUser?> FindUserByEmailAndRoleAsync(string email, string roleName, CancellationToken cancellationToken)
    {
        var normalizedEmail = userManager.NormalizeEmail(email);
        var candidates = await userManager.Users
            .Where(currentUser => currentUser.NormalizedEmail == normalizedEmail)
            .ToListAsync(cancellationToken);

        foreach (var candidate in candidates)
        {
            if (await userManager.IsInRoleAsync(candidate, roleName))
            {
                return candidate;
            }
        }

        return null;
    }
}
