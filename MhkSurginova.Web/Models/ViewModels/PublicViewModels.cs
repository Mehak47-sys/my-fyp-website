using System.ComponentModel.DataAnnotations;

namespace MhkSurginova.Web.Models.ViewModels;

public sealed record NavigationLinkViewModel(string Key, string Label, string Path, string Group);

public sealed record HeaderLinkViewModel(string Label, string Path, bool IsActive);

public sealed class PublicNavigationViewModel
{
    public IReadOnlyList<HeaderLinkViewModel> MainLinks { get; init; } = Array.Empty<HeaderLinkViewModel>();

    public IReadOnlyList<CategorySummaryViewModel> Categories { get; init; } = Array.Empty<CategorySummaryViewModel>();

    public IReadOnlyList<HeaderLinkViewModel> FooterLinks { get; init; } = Array.Empty<HeaderLinkViewModel>();

    public int CartCount { get; init; }

    public bool IsAuthenticated { get; init; }

    public string AccountLabel { get; init; } = "Login";

    public string AccountPath { get; init; } = "/Account/Login";

    public string SecondaryAccountLabel { get; init; } = "Register";

    public string SecondaryAccountPath { get; init; } = "/Account/Register";
}

public sealed record MetricCardViewModel(string Label, string Value, string Detail, string Tone);

public sealed record CategorySummaryViewModel(
    int Id,
    string RouteKey,
    string Name,
    string Headline,
    string Summary,
    string ImageUrl,
    string AccentIcon,
    int ProductCount);

public sealed record ProductSummaryViewModel(
    int Id,
    string Slug,
    string CategoryRouteKey,
    string CategoryName,
    string Name,
    string Sku,
    string Summary,
    string ImageUrl,
    string Badge,
    decimal Price,
    decimal? CompareAtPrice,
    string? VideoUrl,
    string? ExternalLink,
    int StockQuantity,
    string Material,
    string ComplianceNotes);

public sealed record InfoBlockViewModel(string Icon, string Title, string Description, string LinkLabel, string LinkPath);

public sealed record FlowStepViewModel(string Step, string Title, string Description);

public sealed record TableRowViewModel(
    string Primary,
    string Secondary,
    string Tertiary,
    string Status,
    string ActionLabel,
    string ActionPath);

public sealed record SpecItemViewModel(string Label, string Value);

public sealed record RelatedPageCardViewModel(string Title, string Description, string Path, string Icon);

public sealed class CartLineViewModel
{
    public int ProductId { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Sku { get; init; } = string.Empty;

    public string CategoryName { get; init; } = string.Empty;

    public string CategoryRouteKey { get; init; } = string.Empty;

    public string ImageUrl { get; init; } = string.Empty;

    public int Quantity { get; init; }

    public decimal UnitPrice { get; init; }

    public int StockQuantity { get; init; }

    public string Badge { get; init; } = string.Empty;

    public decimal LineTotal => UnitPrice * Quantity;
}

public sealed class OrderSummaryViewModel
{
    public decimal Subtotal { get; init; }

    public decimal Shipping { get; init; }

    public decimal Tax { get; init; }

    public decimal Discount { get; init; }

    public decimal Total => Subtotal + Shipping + Tax - Discount;
}

public sealed record TrackingEventViewModel(DateTimeOffset Timestamp, string Title, string Description, string StatusTone);

public sealed class TrackedOrderViewModel
{
    public int Id { get; init; }

    public string OrderNumber { get; init; } = string.Empty;

    public string TrackingNumber { get; init; } = string.Empty;

    public string CustomerName { get; init; } = string.Empty;

    public string Organization { get; init; } = string.Empty;

    public string TaxId { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    public string ShipmentStatus { get; init; } = string.Empty;

    public DateTimeOffset PlacedAtUtc { get; init; }

    public DateTimeOffset EstimatedDeliveryUtc { get; init; }

    public OrderSummaryViewModel Summary { get; init; } = new();

    public IReadOnlyList<CartLineViewModel> Items { get; init; } = Array.Empty<CartLineViewModel>();

    public IReadOnlyList<TrackingEventViewModel> Timeline { get; init; } = Array.Empty<TrackingEventViewModel>();
}

public sealed class HomeIndexViewModel
{
    public IReadOnlyList<CategorySummaryViewModel> Categories { get; init; } = Array.Empty<CategorySummaryViewModel>();

    public IReadOnlyList<ProductSummaryViewModel> FeaturedProducts { get; init; } = Array.Empty<ProductSummaryViewModel>();

    public IReadOnlyList<HeroAppIconViewModel> HeroAppIcons { get; init; } = Array.Empty<HeroAppIconViewModel>();

    public IReadOnlyList<MetricCardViewModel> Metrics { get; init; } = Array.Empty<MetricCardViewModel>();

    public IReadOnlyList<RelatedPageCardViewModel> OperationsLinks { get; init; } = Array.Empty<RelatedPageCardViewModel>();

    public IReadOnlyList<FlowStepViewModel> CommerceFlow { get; init; } = Array.Empty<FlowStepViewModel>();
}

public sealed record HeroAppIconViewModel(
    string Name,
    string PlatformKey,
    string IconUrl,
    string LinkUrl,
    string AccentColor);

public sealed class CategoryPageViewModel
{
    public CategorySummaryViewModel Category { get; init; } = null!;

    public IReadOnlyList<CategorySummaryViewModel> SiblingCategories { get; init; } = Array.Empty<CategorySummaryViewModel>();

    public IReadOnlyList<ProductSummaryViewModel> Products { get; init; } = Array.Empty<ProductSummaryViewModel>();

    public IReadOnlyList<MetricCardViewModel> Highlights { get; init; } = Array.Empty<MetricCardViewModel>();

    public IReadOnlyList<RelatedPageCardViewModel> RelatedPages { get; init; } = Array.Empty<RelatedPageCardViewModel>();
}

public sealed class ProductDetailsViewModel
{
    public ProductSummaryViewModel Product { get; init; } = null!;

    public CategorySummaryViewModel Category { get; init; } = null!;

    public string LongDescription { get; init; } = string.Empty;

    public string Packaging { get; init; } = string.Empty;

    public int LeadTimeDays { get; init; }

    public IReadOnlyList<string> Highlights { get; init; } = Array.Empty<string>();

    public IReadOnlyList<SpecItemViewModel> Specifications { get; init; } = Array.Empty<SpecItemViewModel>();

    public IReadOnlyList<ProductSummaryViewModel> RelatedProducts { get; init; } = Array.Empty<ProductSummaryViewModel>();

    public IReadOnlyList<RelatedPageCardViewModel> RelatedPages { get; init; } = Array.Empty<RelatedPageCardViewModel>();

    public IReadOnlyList<ProductGalleryImageViewModel> Gallery { get; init; } = Array.Empty<ProductGalleryImageViewModel>();

    public IReadOnlyList<ProductReviewViewModel> Reviews { get; init; } = Array.Empty<ProductReviewViewModel>();

    public ReviewInputModel ReviewForm { get; init; } = new();

    public bool CanSubmitReview { get; init; }
}

public sealed class CartPageViewModel
{
    public IReadOnlyList<CartLineViewModel> Items { get; init; } = Array.Empty<CartLineViewModel>();

    public OrderSummaryViewModel Summary { get; init; } = new();

    public IReadOnlyList<RelatedPageCardViewModel> RecommendedLinks { get; init; } = Array.Empty<RelatedPageCardViewModel>();
}

public sealed class CheckoutInputModel
{
    [MaxLength(120)]
    [Required]
    public string CustomerName { get; set; } = "Dr. Ayesha Rahman";

    [EmailAddress]
    [MaxLength(160)]
    [Required]
    public string CustomerEmail { get; set; } = "ayesha.rahman@stjudemedical.org";

    [MaxLength(160)]
    [Required]
    public string Organization { get; set; } = "St. Jude Medical Center";

    [MaxLength(160)]
    [Required]
    public string Department { get; set; } = "Surgical Oncology Dept.";

    [MaxLength(40)]
    [Required]
    public string Phone { get; set; } = "+1 (213) 555-0170";

    [Display(Name = "Tax ID")]
    [MaxLength(80)]
    [Required(ErrorMessage = "Tax ID is required.")]
    public string TaxId { get; set; } = string.Empty;

    [MaxLength(200)]
    [Required]
    public string AddressLine1 { get; set; } = "700 Clinical Way, Plaza 4";

    [MaxLength(120)]
    [Required]
    public string City { get; set; } = "Los Angeles";

    [MaxLength(120)]
    [Required]
    public string Region { get; set; } = "CA";

    [MaxLength(30)]
    [Required]
    public string PostalCode { get; set; } = "90001";

    [MaxLength(120)]
    [Required]
    public string Country { get; set; } = "United States";

    [MaxLength(60)]
    [Required]
    public string PaymentMethod { get; set; } = "Manual Bank Transfer";

    [MaxLength(1000)]
    public string OrderNotes { get; set; } = string.Empty;
}

public sealed class CheckoutPageViewModel
{
    public CheckoutInputModel Checkout { get; init; } = new();

    public IReadOnlyList<CartLineViewModel> Items { get; init; } = Array.Empty<CartLineViewModel>();

    public OrderSummaryViewModel Summary { get; init; } = new();

    public PaymentInstructionsViewModel PaymentInstructions { get; init; } = new();

    public bool RequiresLogin { get; init; }

    public bool RequiresCustomerAccount { get; init; }

    public string CheckoutLoginPath { get; init; } = "/Account/Login?returnUrl=%2FCheckout";
}

public sealed class OrderTrackingViewModel
{
    public string TrackingNumber { get; init; } = string.Empty;

    public bool CheckoutComplete { get; init; }

    public TrackedOrderViewModel? Order { get; init; }

    public IReadOnlyList<RelatedPageCardViewModel> RelatedPages { get; init; } = Array.Empty<RelatedPageCardViewModel>();
}

public sealed class InfoPageViewModel
{
    public string Key { get; init; } = string.Empty;

    public string Eyebrow { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public string HeroImageUrl { get; init; } = string.Empty;

    public IReadOnlyList<MetricCardViewModel> Metrics { get; init; } = Array.Empty<MetricCardViewModel>();

    public IReadOnlyList<InfoBlockViewModel> Highlights { get; init; } = Array.Empty<InfoBlockViewModel>();

    public IReadOnlyList<FlowStepViewModel> FlowSteps { get; init; } = Array.Empty<FlowStepViewModel>();

    public IReadOnlyList<TableRowViewModel> LedgerRows { get; init; } = Array.Empty<TableRowViewModel>();

    public IReadOnlyList<RelatedPageCardViewModel> RelatedPages { get; init; } = Array.Empty<RelatedPageCardViewModel>();
}

public sealed class UserDashboardViewModel
{
    public string ContactName { get; init; } = string.Empty;

    public IReadOnlyList<TrackedOrderViewModel> ActiveOrders { get; init; } = Array.Empty<TrackedOrderViewModel>();

    public IReadOnlyList<RelatedPageCardViewModel> QuickLinks { get; init; } = Array.Empty<RelatedPageCardViewModel>();

    public IReadOnlyList<ProductSummaryViewModel> RecommendedProducts { get; init; } = Array.Empty<ProductSummaryViewModel>();

    public IReadOnlyList<NotificationItemViewModel> Notifications { get; init; } = Array.Empty<NotificationItemViewModel>();
}

public sealed record ProductGalleryImageViewModel(string Url, string AltText, bool IsPrimary);

public sealed record ProductReviewViewModel(
    int Id,
    string CustomerName,
    int Rating,
    string Title,
    string Comment,
    DateTimeOffset CreatedAtUtc);

public sealed class ReviewInputModel
{
    [Required]
    public int ProductId { get; set; }

    [Range(1, 5)]
    public int Rating { get; set; } = 5;

    [MaxLength(140)]
    [Required]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1200)]
    [Required]
    public string Comment { get; set; } = string.Empty;
}

public sealed class ProductCatalogQueryViewModel
{
    public string? Query { get; set; }

    public string? Category { get; set; }

    public string Sort { get; set; } = "featured";

    public int Page { get; set; } = 1;
}

public sealed class ProductCatalogViewModel
{
    public ProductCatalogQueryViewModel Query { get; init; } = new();

    public IReadOnlyList<CategorySummaryViewModel> Categories { get; init; } = Array.Empty<CategorySummaryViewModel>();

    public IReadOnlyList<ProductSummaryViewModel> Products { get; init; } = Array.Empty<ProductSummaryViewModel>();

    public int TotalResults { get; init; }

    public int PageSize { get; init; }

    public int TotalPages { get; init; }
}

public sealed class CategoriesIndexViewModel
{
    public IReadOnlyList<CategorySummaryViewModel> Categories { get; init; } = Array.Empty<CategorySummaryViewModel>();

    public IReadOnlyList<ProductSummaryViewModel> FeaturedProducts { get; init; } = Array.Empty<ProductSummaryViewModel>();
}

public sealed class PaymentInstructionsViewModel
{
    public string Title { get; init; } = string.Empty;

    public string InstructionText { get; init; } = string.Empty;

    public string AccountTitle { get; init; } = string.Empty;

    public string AccountNumber { get; init; } = string.Empty;

    public string BankName { get; init; } = string.Empty;

    public string TransferNote { get; init; } = string.Empty;

    public string OrderConfirmationNote { get; init; } = string.Empty;

    public string SupportEmail { get; init; } = string.Empty;

    public string SupportPhone { get; init; } = string.Empty;
}

public sealed class OrderConfirmationViewModel
{
    public string OrderNumber { get; init; } = string.Empty;

    public string TrackingNumber { get; init; } = string.Empty;

    public string CustomerName { get; init; } = string.Empty;

    public PaymentInstructionsViewModel PaymentInstructions { get; init; } = new();
}

public sealed class CustomerOrdersViewModel
{
    public IReadOnlyList<TrackedOrderViewModel> Orders { get; init; } = Array.Empty<TrackedOrderViewModel>();
}

public sealed record NotificationItemViewModel(
    int Id,
    string Title,
    string Message,
    string Type,
    string LinkPath,
    bool IsRead,
    DateTimeOffset CreatedAtUtc);

public sealed class LoginInputModel
{
    [Display(Name = "Email / ID")]
    [MaxLength(160)]
    [Required(ErrorMessage = "Email or ID is required.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

public sealed class RegisterInputModel
{
    [MaxLength(120)]
    [Required]
    public string FullName { get; set; } = string.Empty;

    [EmailAddress]
    [Required]
    public string Email { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [Compare(nameof(Password))]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed class TrackOrderLookupViewModel
{
    public string TrackingNumber { get; set; } = string.Empty;

    public TrackedOrderViewModel? Order { get; init; }
}

public sealed record PageMapSectionViewModel(string Title, IReadOnlyList<PageMapEntryViewModel> Entries);

public sealed record PageMapEntryViewModel(string Label, string Path, string Area, string Notes);

public sealed class PageMapViewModel
{
    public DateTimeOffset GeneratedAtUtc { get; init; } = DateTimeOffset.UtcNow;

    public IReadOnlyList<PageMapSectionViewModel> Sections { get; init; } = Array.Empty<PageMapSectionViewModel>();
}
