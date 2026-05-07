using Microsoft.EntityFrameworkCore;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.ViewModels;

namespace MhkSurginova.Web.Services;

public sealed class OperationsService(AppDbContext dbContext) : IOperationsService
{
    public async Task<InfoPageViewModel> GetProcurementAsync(CancellationToken cancellationToken = default)
    {
        var recentProducts = await dbContext.Products
            .Include(product => product.Category)
            .Where(product => !AdminProductDisplayFilter.HiddenProductSkus.Contains(product.Sku))
            .OrderByDescending(product => product.Featured)
            .ThenBy(product => product.Name)
            .Take(4)
            .ToListAsync(cancellationToken);

        return new InfoPageViewModel
        {
            Key = "procurement",
            Eyebrow = "Admin Operations",
            Title = "Product Purchase",
            Summary = "Supplier readiness, sourcing clarity, and replenishment planning built on the same catalog records used publicly.",
            HeroImageUrl = recentProducts.FirstOrDefault()?.ImageUrl ?? string.Empty,
            Metrics = new[]
            {
                new MetricCardViewModel("Suppliers", "24", "Operational sourcing lanes imported from the original procurement design.", "primary"),
                new MetricCardViewModel("Live SKUs", (await dbContext.Products.CountAsync(cancellationToken)).ToString(), "Catalog changes immediately reflect in procurement planning.", "calm"),
                new MetricCardViewModel("Active Orders", (await dbContext.Orders.CountAsync(cancellationToken)).ToString(), "New orders feed the procurement queue in real time.", "accent")
            },
            Highlights = new[]
            {
                new InfoBlockViewModel("inventory_2", "Product Readiness", "Product and stock changes now flow directly from admin product management.", "Manage Products", "/admin/products"),
                new InfoBlockViewModel("payments", "Payment Verification", "Orders remain pending until manual payment instructions are confirmed.", "Payment Settings", "/admin/settings/payment"),
                new InfoBlockViewModel("local_shipping", "DC Order Handoff", "Approved orders move into DC order management without dead-end navigation.", "Open DC Order Management", "/admin/logistics")
            },
            FlowSteps = new[]
            {
                new FlowStepViewModel("01", "Order enters system", "Customer checkout creates a real order record and admin notification."),
                new FlowStepViewModel("02", "Finance clears payment", "Manual payment details are validated through configurable payment settings."),
                new FlowStepViewModel("03", "Product purchase allocates supply", "Live stock and lead time guide sourcing decisions."),
                new FlowStepViewModel("04", "Operations release dispatch", "Approved orders move to instruments clean and DC order management pages.")
            },
            LedgerRows = recentProducts.Select(product => new TableRowViewModel(
                product.Name,
                product.Category.Name,
                product.Sku,
                product.StockQuantity > 10 ? "Ready" : "Replenish",
                "Edit",
                $"/admin/products/edit/{product.Id}")).ToArray(),
            RelatedPages = new[]
            {
                new RelatedPageCardViewModel("Stock Manage", "Check stock levels and low-stock alerts.", "/admin/inventory", "warehouse"),
                new RelatedPageCardViewModel("Orders", "Review newly placed orders.", "/admin/orders", "shopping_cart"),
                new RelatedPageCardViewModel("Instruments Clean", "Continue into sterile workflow validation.", "/admin/sterilization", "biotech")
            }
        };
    }

    public async Task<InfoPageViewModel> GetSterilizationAsync(CancellationToken cancellationToken = default)
    {
        var products = await dbContext.Products
            .Where(product => !AdminProductDisplayFilter.HiddenProductSkus.Contains(product.Sku))
            .OrderBy(product => product.SterilizationMethod)
            .ThenBy(product => product.Name)
            .Take(4)
            .ToListAsync(cancellationToken);

        return new InfoPageViewModel
        {
            Key = "sterilization",
            Eyebrow = "Clinical QA",
            Title = "Instruments Clean",
            Summary = "Instrument cleaning methods, compliance details, and packaging data remain connected across products, orders, and returns.",
            HeroImageUrl = products.FirstOrDefault()?.ImageUrl ?? string.Empty,
            Metrics = new[]
            {
                new MetricCardViewModel("Methods", "4", "Gamma, EO, steam, and low-temp process coverage.", "primary"),
                new MetricCardViewModel("Products", (await dbContext.Products.CountAsync(cancellationToken)).ToString(), "Every product detail page exposes sterilization and compliance data.", "calm"),
                new MetricCardViewModel("Returns", (await dbContext.ReturnRequests.CountAsync(cancellationToken)).ToString(), "Returns remain visible for packaging and QA follow-up.", "warning")
            },
            Highlights = new[]
            {
                new InfoBlockViewModel("biotech", "Method Visibility", "Instrument cleaning data is shared between public product pages and internal QA workflows.", "Open Products", "/admin/products"),
                new InfoBlockViewModel("assignment_return", "Return Investigation", "Packaging concerns can be reviewed alongside returns and order history.", "Open Returns", "/admin/returns"),
                new InfoBlockViewModel("analytics", "Compliance Profit / Loss", "Profit / loss includes category and stock pressure visibility.", "Open Profit / Loss", "/admin/analytics")
            },
            FlowSteps = new[]
            {
                new FlowStepViewModel("01", "Review materials", "Confirm material and sterilization compatibility."),
                new FlowStepViewModel("02", "Validate packaging", "Ensure packaging aligns with dispatch and hospital intake needs."),
                new FlowStepViewModel("03", "Release order", "Mark clean handoff to logistics and procurement."),
                new FlowStepViewModel("04", "Monitor issues", "Use returns and notifications for exception handling.")
            },
            LedgerRows = products.Select(product => new TableRowViewModel(
                product.Name,
                product.SterilizationMethod,
                product.Packaging,
                product.StockQuantity > 0 ? "Validated" : "Out",
                "Inspect",
                $"/Products/{product.Slug}")).ToArray(),
            RelatedPages = new[]
            {
                new RelatedPageCardViewModel("Returns", "Handle packaging and refund requests.", "/admin/returns", "assignment_return"),
                new RelatedPageCardViewModel("Stock Manage", "Inspect stock and lead-time pressure.", "/admin/inventory", "inventory"),
                new RelatedPageCardViewModel("Notifications", "Review QA-related alerts.", "/admin/notifications", "notifications")
            }
        };
    }

    public async Task<InfoPageViewModel> GetLogisticsAsync(CancellationToken cancellationToken = default)
    {
        var orders = (await dbContext.Orders
                .ToListAsync(cancellationToken))
            .OrderByDescending(order => order.PlacedAtUtc)
            .Take(5)
            .ToList();

        return new InfoPageViewModel
        {
            Key = "logistics",
            Eyebrow = "Fulfillment",
            Title = "DC Order Management",
            Summary = "Shipment progression, tracking visibility, and dispatch readiness driven by real order data.",
            HeroImageUrl = orders.Count > 0 ? "https://lh3.googleusercontent.com/aida-public/AB6AXuA7DqJtql8LCJC8ZFy1lOoAKm_rk8jYrX7Ky8aPpIn3ApRDkVm66MOzUfTA9g0M77lcAJTeelrLBU5UTjFlrtEeLIu1LgRFORmvc7hFfGJ29O9zW8d58T18pUKHI6TeimeoQBDp637_kAVRgS6uxqB-rPpbC60s3M7VnAXoWQpxgE4PMvId3cKgf9WXKF588Jl8oVnH7FcmoiuGxvETDVOMEz-LnuFQMmbaghYJiZliqxVQ_x8su38qeEmF_tyQWsb4x6b2PiqQ3Tg" : string.Empty,
            Metrics = new[]
            {
                new MetricCardViewModel("Tracked Orders", orders.Count.ToString(), "Order creation and admin status updates stay synchronized.", "primary"),
                new MetricCardViewModel("Pending Dispatch", orders.Count(order => order.Status != "Delivered").ToString(), "Internal order states are visible to the customer dashboard.", "calm"),
                new MetricCardViewModel("Return Reviews", (await dbContext.ReturnRequests.CountAsync(cancellationToken)).ToString(), "Returns remain linked to order and tracking data.", "accent")
            },
            Highlights = new[]
            {
                new InfoBlockViewModel("travel_explore", "Customer Tracking", "Tracking is reachable from account pages, confirmation screens, and footer utilities.", "Track Orders", "/Order/Tracking"),
                new InfoBlockViewModel("shopping_cart", "Order Detail", "Admin can update order status from detailed order views.", "Open Orders", "/admin/orders"),
                new InfoBlockViewModel("notifications", "Status Alerts", "Order status changes can notify the customer in-app and by email.", "Notifications", "/admin/notifications")
            },
            FlowSteps = new[]
            {
                new FlowStepViewModel("01", "Order confirmed", "Customer checkout creates a trackable order reference."),
                new FlowStepViewModel("02", "Operations prepare dispatch", "Product purchase and instruments clean updates complete the release path."),
                new FlowStepViewModel("03", "Tracking published", "Customers can review the timeline from dashboard or direct lookup."),
                new FlowStepViewModel("04", "Exceptions handled", "Returns and notifications close the loop.")
            },
            LedgerRows = orders.Select(order => new TableRowViewModel(
                order.OrderNumber,
                order.Organization,
                order.TrackingNumber,
                order.Status,
                "Open",
                $"/admin/orders/{order.Id}")).ToArray(),
            RelatedPages = new[]
            {
                new RelatedPageCardViewModel("Orders", "Review and update order detail records.", "/admin/orders", "shopping_cart"),
                new RelatedPageCardViewModel("Returns", "Resolve logistics-related issues.", "/admin/returns", "assignment_return"),
                new RelatedPageCardViewModel("Product Purchase", "Go back to sourcing oversight.", "/admin/procurement", "partner_exchange")
            }
        };
    }

    public async Task<InfoPageViewModel> GetAnalyticsAsync(CancellationToken cancellationToken = default)
    {
        var categories = await dbContext.Categories
            .Include(category => category.Products)
            .OrderBy(category => category.DisplayOrder)
            .ToListAsync(cancellationToken);

        return new InfoPageViewModel
        {
            Key = "analytics",
            Eyebrow = "Admin Intelligence",
            Title = "Profit / Loss",
            Summary = "Category mix, order volume, and stock pressure drawn directly from live catalog and order records.",
            HeroImageUrl = "https://lh3.googleusercontent.com/aida-public/AB6AXuCRH2Oykf5PmFZldSJtSEfTlLOsmYRFy5GVFQifS5kjAAgA87SPBbuxO-SdWyPhTXeiDKIQ4nKI_2GUGiV4oWHUDtu-rNkBCfbd2AwcSzxmJy9Kb4bTvx3cUAjow7FaInzlgIDUv_SXhyLGc2mssWnFaCHfaFE-xxs0DSUhgjaMKWT4Tk0s-UGKJBenMKKPG8qLpPPiacErxVsn7TzCU6QoIUHMGpx5TaI2eC-40VVoGt9hKAHKo2qO9uHyi72e4xs2KCios9YwIvU",
            Metrics = new[]
            {
                new MetricCardViewModel("Categories", categories.Count.ToString(), "All discovered and generated categories now live under one system.", "primary"),
                new MetricCardViewModel("Orders", (await dbContext.Orders.CountAsync(cancellationToken)).ToString(), "Admin order volume reflects real checkout activity.", "accent"),
                new MetricCardViewModel("Low Stock", categories.Sum(category => category.Products.Count(product => product.StockQuantity < 10)).ToString(), "Low-stock pressure is surfaced for operations teams.", "warning")
            },
            Highlights = new[]
            {
                new InfoBlockViewModel("category", "Category Coverage", "The multiple orthopedic export pages were consolidated into a single category-driven flow.", "Open Categories", "/admin/categories"),
                new InfoBlockViewModel("inventory", "Stock Awareness", "Stock management stays connected to product CRUD and checkout deductions.", "Open Stock Manage", "/admin/inventory"),
                new InfoBlockViewModel("reviews", "Review Visibility", "Customer reviews create moderation alerts inside notifications.", "Open Notifications", "/admin/notifications")
            },
            FlowSteps = new[]
            {
                new FlowStepViewModel("01", "Catalog data collected", "Categories and products supply the analytics base."),
                new FlowStepViewModel("02", "Customer actions recorded", "Cart, checkout, and reviews produce operational signals."),
                new FlowStepViewModel("03", "Admin review loop", "Orders, notifications, and stock management form the decision layer."),
                new FlowStepViewModel("04", "Settings and updates", "Payment settings and order updates feed back into customer flow.")
            },
            LedgerRows = categories.Select(category => new TableRowViewModel(
                category.Name,
                $"{category.Products.Count} products",
                $"{category.Products.Count(product => product.StockQuantity < 10)} low stock",
                category.Featured ? "Featured" : "Published",
                "Open",
                $"/admin/categories?editId={category.Id}")).ToArray(),
            RelatedPages = new[]
            {
                new RelatedPageCardViewModel("Stock Manage", "Review stock movements and pressure.", "/admin/inventory", "warehouse"),
                new RelatedPageCardViewModel("Orders", "Inspect order conversion and tracking.", "/admin/orders", "shopping_cart"),
                new RelatedPageCardViewModel("Payment Settings", "Control checkout payment instructions.", "/admin/settings/payment", "payments")
            }
        };
    }
}
