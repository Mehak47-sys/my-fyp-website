using Microsoft.AspNetCore.Mvc;
using MhkSurginova.Web.Models;
using MhkSurginova.Web.Models.ViewModels;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Controllers;

public sealed class HomeController(ICatalogService catalogService) : Controller
{
    [HttpGet("/")]
    [HttpGet("/Home")]
    [HttpGet("/Home/Index")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await catalogService.GetHomeAsync(cancellationToken));

    [HttpGet("/Home/Support")]
    [HttpGet("/Contact")]
    public IActionResult Support() =>
        View(new InfoPageViewModel
        {
            Key = "support",
            Eyebrow = "Customer Support",
            Title = "Clinical Support and Order Assistance",
            Summary = "Reach MHK Surginova for procurement questions, product suitability guidance, payment confirmations, and order tracking support.",
            HeroImageUrl = "https://lh3.googleusercontent.com/aida-public/AB6AXuCRH2Oykf5PmFZldSJtSEfTlLOsmYRFy5GVFQifS5kjAAgA87SPBbuxO-SdWyPhTXeiDKIQ4nKI_2GUGiV4oWHUDtu-rNkBCfbd2AwcSzxmJy9Kb4bTvx3cUAjow7FaInzlgIDUv_SXhyLGc2mssWnFaCHfaFE-xxs0DSUhgjaMKWT4Tk0s-UGKJBenMKKPG8qLpPPiacErxVsn7TzCU6QoIUHMGpx5TaI2eC-40VVoGt9hKAHKo2qO9uHyi72e4xs2KCios9YwIvU",
            Metrics = new[]
            {
                new MetricCardViewModel("Support Email", "mhksurginova@gmail.com", "Send payment slips, quote requests, or support questions.", "primary"),
                new MetricCardViewModel("Response Window", "Within 1 business day", "Operational teams review customer support items promptly.", "accent"),
                new MetricCardViewModel("Account Help", "Dashboard + Tracking", "Customers can review orders and tracking from their account area.", "calm")
            },
            Highlights = new[]
            {
                new InfoBlockViewModel("mail", "Email Support", "Use the support address for payment confirmations and product inquiries.", "Open mail", "mailto:mhksurginova@gmail.com"),
                new InfoBlockViewModel("travel_explore", "Track Order", "Use your order tracking number for shipment visibility.", "Track order", "/Order/Tracking"),
                new InfoBlockViewModel("person", "Customer Dashboard", "Signed-in customers can manage recent orders from one account hub.", "Open dashboard", "/User/Dashboard")
            },
            FlowSteps = new[]
            {
                new FlowStepViewModel("01", "Browse products", "Start from categories or the searchable products catalog."),
                new FlowStepViewModel("02", "Place an order", "Add items to cart or choose Buy Now to continue to checkout."),
                new FlowStepViewModel("03", "Confirm payment", "Follow admin-managed payment instructions and share confirmation if needed."),
                new FlowStepViewModel("04", "Track fulfillment", "Use your dashboard or tracking page for order visibility.")
            },
            LedgerRows = new[]
            {
                new TableRowViewModel("General inquiries", "Product fit and procurement guidance", "mhksurginova@gmail.com", "Open", "Email", "mailto:mhksurginova@gmail.com"),
                new TableRowViewModel("Order tracking", "Shipment visibility and fulfillment updates", "/Order/Tracking", "Open", "Track", "/Order/Tracking"),
                new TableRowViewModel("Customer dashboard", "Saved orders and account alerts", "/User/Dashboard", "Login required", "Open", "/User/Dashboard")
            },
            RelatedPages = new[]
            {
                new RelatedPageCardViewModel("Categories", "Browse product specialties from one entry point.", "/Categories", "category"),
                new RelatedPageCardViewModel("Products", "Search and filter the full surgical catalog.", "/Products", "inventory_2"),
                new RelatedPageCardViewModel("Track Order", "Look up shipment progress by tracking number.", "/Order/Tracking", "travel_explore")
            }
        });

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    [HttpGet("/Home/Error")]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = HttpContext.TraceIdentifier });
}
