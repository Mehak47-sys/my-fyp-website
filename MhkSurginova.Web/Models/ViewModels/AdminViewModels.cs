using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace MhkSurginova.Web.Models.ViewModels;

public sealed record AdminMetricCardViewModel(string Icon, string Label, string Value, string Detail, string Tone);

public sealed record AdminNavigationItemViewModel(string Label, string Path, string Icon, bool IsActive);

public sealed record AdminProductRowViewModel(
    int Id,
    string ImageUrl,
    string Name,
    string CategoryName,
    string CategoryRouteKey,
    string Sku,
    decimal Price,
    int StockQuantity,
    bool Featured,
    string Badge,
    string Status);

public sealed record AdminCategoryRowViewModel(
    int Id,
    string ImageUrl,
    string RouteKey,
    string Name,
    string Headline,
    int ProductCount,
    bool Featured,
    int DisplayOrder);

public sealed record CategoryChoiceViewModel(int Id, string Name, string RouteKey);

public sealed record AdminOrderRowViewModel(
    int Id,
    string OrderNumber,
    string TrackingNumber,
    string CustomerName,
    string Organization,
    string TaxId,
    string Status,
    decimal Total,
    DateTimeOffset PlacedAtUtc,
    int ItemCount);

public sealed record AdminReturnRowViewModel(
    int Id,
    string OrderNumber,
    string TrackingNumber,
    string Status,
    string Reason,
    DateTimeOffset RequestedAtUtc);

public sealed record InventoryRowViewModel(
    int ProductId,
    string ProductName,
    string CategoryName,
    string Sku,
    int StockQuantity,
    int LeadTimeDays,
    string Badge,
    bool NeedsAttention);

public sealed record CategoryBreakdownViewModel(string CategoryName, int ProductCount, decimal RevenueShare, int LowStockProducts);

public sealed class AdminDashboardViewModel
{
    public IReadOnlyList<AdminMetricCardViewModel> Metrics { get; init; } = Array.Empty<AdminMetricCardViewModel>();

    public IReadOnlyList<CategoryBreakdownViewModel> CategoryBreakdown { get; init; } = Array.Empty<CategoryBreakdownViewModel>();

    public IReadOnlyList<AdminOrderRowViewModel> RecentOrders { get; init; } = Array.Empty<AdminOrderRowViewModel>();

    public IReadOnlyList<InventoryRowViewModel> LowStockProducts { get; init; } = Array.Empty<InventoryRowViewModel>();
}

public sealed class AdminProductsViewModel
{
    public IReadOnlyList<AdminProductRowViewModel> Products { get; init; } = Array.Empty<AdminProductRowViewModel>();
}

public sealed class ProductEditorViewModel
{
    public AdminProductInputModel Input { get; init; } = new();

    public IReadOnlyList<CategoryChoiceViewModel> Categories { get; init; } = Array.Empty<CategoryChoiceViewModel>();

    public bool IsEditMode => Input.Id.HasValue;
}

public sealed class CategoriesViewModel
{
    public IReadOnlyList<AdminCategoryRowViewModel> Categories { get; init; } = Array.Empty<AdminCategoryRowViewModel>();

    public AdminCategoryInputModel Editor { get; init; } = new();
}

public sealed record AdminHeroAppIconRowViewModel(
    int Id,
    string Name,
    string PlatformKey,
    string IconUrl,
    string LinkUrl,
    string AccentColor,
    int DisplayOrder,
    bool IsActive);

public sealed class HeroAppIconsViewModel
{
    public IReadOnlyList<AdminHeroAppIconRowViewModel> Icons { get; init; } = Array.Empty<AdminHeroAppIconRowViewModel>();

    public AdminHeroAppIconInputModel Editor { get; init; } = new();
}

public sealed class OrdersViewModel
{
    public IReadOnlyList<AdminMetricCardViewModel> Metrics { get; init; } = Array.Empty<AdminMetricCardViewModel>();

    public IReadOnlyList<AdminOrderRowViewModel> Orders { get; init; } = Array.Empty<AdminOrderRowViewModel>();
}

public sealed class AdminOrderDetailsViewModel
{
    public AdminOrderRowViewModel Order { get; init; } = null!;

    public IReadOnlyList<CartLineViewModel> Items { get; init; } = Array.Empty<CartLineViewModel>();

    public IReadOnlyList<TrackingEventViewModel> Timeline { get; init; } = Array.Empty<TrackingEventViewModel>();

    public AdminOrderStatusInputModel UpdateStatus { get; init; } = new();
}

public sealed class ReturnsViewModel
{
    public IReadOnlyList<AdminMetricCardViewModel> Metrics { get; init; } = Array.Empty<AdminMetricCardViewModel>();

    public IReadOnlyList<AdminReturnRowViewModel> Returns { get; init; } = Array.Empty<AdminReturnRowViewModel>();
}

public sealed class InventoryViewModel
{
    public IReadOnlyList<AdminMetricCardViewModel> Metrics { get; init; } = Array.Empty<AdminMetricCardViewModel>();

    public IReadOnlyList<InventoryRowViewModel> Rows { get; init; } = Array.Empty<InventoryRowViewModel>();
}

public sealed class AdminAnalyticsViewModel
{
    public IReadOnlyList<AdminMetricCardViewModel> Metrics { get; init; } = Array.Empty<AdminMetricCardViewModel>();

    public IReadOnlyList<CategoryBreakdownViewModel> CategoryBreakdown { get; init; } = Array.Empty<CategoryBreakdownViewModel>();

    public IReadOnlyList<AdminOrderRowViewModel> TopOrders { get; init; } = Array.Empty<AdminOrderRowViewModel>();
}

public sealed class ProfileViewModel
{
    public AdminProfileInputModel Input { get; init; } = new();

    public IReadOnlyList<AdminMetricCardViewModel> Metrics { get; init; } = Array.Empty<AdminMetricCardViewModel>();
}

public sealed record AdminNotificationRowViewModel(
    int Id,
    string Type,
    string Title,
    string Message,
    string LinkPath,
    bool IsRead,
    DateTimeOffset CreatedAtUtc,
    int? ReviewId);

public sealed class AdminNotificationsViewModel
{
    public IReadOnlyList<AdminMetricCardViewModel> Metrics { get; init; } = Array.Empty<AdminMetricCardViewModel>();

    public IReadOnlyList<AdminNotificationRowViewModel> Notifications { get; init; } = Array.Empty<AdminNotificationRowViewModel>();
}

public sealed class PaymentSettingsViewModel
{
    public AdminPaymentSettingsInputModel Input { get; init; } = new();
}

public sealed record SeoPageOptionViewModel(string PageKey, string Label);

public sealed record SeoSettingRowViewModel(
    int Id,
    string PageKey,
    string MetaTitle,
    string MetaDescription,
    string MetaKeywords,
    DateTime CreatedAt);

public sealed class SeoSettingsViewModel
{
    public AdminSeoSettingInputModel Input { get; init; } = new();

    public IReadOnlyList<SeoPageOptionViewModel> PageOptions { get; init; } = Array.Empty<SeoPageOptionViewModel>();

    public IReadOnlyList<SeoSettingRowViewModel> Settings { get; init; } = Array.Empty<SeoSettingRowViewModel>();
}

public sealed class AdminProductInputModel
{
    public int? Id { get; set; }

    [Required]
    public int CategoryId { get; set; }

    [MaxLength(160)]
    [Required]
    public string Name { get; set; } = string.Empty;

    [MaxLength(120)]
    [Required]
    public string Slug { get; set; } = string.Empty;

    [MaxLength(32)]
    [Required]
    public string Sku { get; set; } = string.Empty;

    [MaxLength(120)]
    [Required]
    public string Badge { get; set; } = string.Empty;

    [MaxLength(260)]
    [Required]
    public string ShortDescription { get; set; } = string.Empty;

    [MaxLength(1400)]
    [Required]
    public string LongDescription { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "1000000")]
    public decimal Price { get; set; }

    [Range(typeof(decimal), "0.00", "1000000")]
    public decimal? CompareAtPrice { get; set; }

    [Range(0, 100000)]
    public int StockQuantity { get; set; }

    [MaxLength(160)]
    [Required]
    public string Material { get; set; } = string.Empty;

    [MaxLength(160)]
    [Required]
    public string SterilizationMethod { get; set; } = string.Empty;

    [MaxLength(260)]
    [Required]
    public string ComplianceNotes { get; set; } = string.Empty;

    [MaxLength(500)]
    [Required]
    public string ClinicalApplication { get; set; } = string.Empty;

    [MaxLength(500)]
    [Required]
    public string Highlights { get; set; } = string.Empty;

    [MaxLength(220)]
    [Required]
    public string Packaging { get; set; } = string.Empty;

    [Range(1, 60)]
    public int LeadTimeDays { get; set; } = 2;

    public bool Featured { get; set; }

    [MaxLength(2048)]
    [Required]
    public string ImageUrl { get; set; } = string.Empty;

    [MaxLength(1024)]
    public string? VideoUrl { get; set; }

    [MaxLength(1024)]
    public string? ExternalLink { get; set; }

    public List<string> RemovedMediaUrls { get; set; } = [];

    public List<IFormFile> ImageFiles { get; set; } = [];

    public IFormFile? VideoFile { get; set; }
}

public sealed class AdminCategoryInputModel
{
    public int? Id { get; set; }

    [MaxLength(64)]
    [Required]
    public string RouteKey { get; set; } = string.Empty;

    [MaxLength(120)]
    [Required]
    public string Name { get; set; } = string.Empty;

    [MaxLength(160)]
    [Required]
    public string Headline { get; set; } = string.Empty;

    [MaxLength(400)]
    [Required]
    public string Summary { get; set; } = string.Empty;

    [MaxLength(600)]
    [Required]
    public string HeroDescription { get; set; } = string.Empty;

    [MaxLength(2048)]
    [Required]
    public string ImageUrl { get; set; } = string.Empty;

    public List<IFormFile> ImageFiles { get; set; } = [];

    [MaxLength(1024)]
    public string VideoUrl { get; set; } = string.Empty;

    public IFormFile? VideoFile { get; set; }

    [MaxLength(64)]
    [Required]
    public string AccentIcon { get; set; } = string.Empty;

    [Range(1, 100)]
    public int DisplayOrder { get; set; } = 1;

    public bool Featured { get; set; } = true;
}

public sealed class AdminHeroAppIconInputModel
{
    public int? Id { get; set; }

    [MaxLength(80)]
    [Required]
    public string Name { get; set; } = string.Empty;

    [MaxLength(40)]
    [Required]
    public string PlatformKey { get; set; } = string.Empty;

    [MaxLength(1024)]
    [Required]
    public string IconUrl { get; set; } = string.Empty;

    [MaxLength(1024)]
    [Required]
    public string LinkUrl { get; set; } = string.Empty;

    [MaxLength(24)]
    [Required]
    public string AccentColor { get; set; } = "#0ea5e9";

    [Range(1, 50)]
    public int DisplayOrder { get; set; } = 1;

    public bool IsActive { get; set; } = true;

    public IFormFile? IconFile { get; set; }
}

public sealed class AdminProfileInputModel
{
    public int Id { get; set; }

    [MaxLength(120)]
    [Required]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(120)]
    [Required]
    public string Title { get; set; } = string.Empty;

    [EmailAddress]
    [MaxLength(160)]
    [Required]
    public string Email { get; set; } = string.Empty;

    [MaxLength(40)]
    [Required]
    public string Phone { get; set; } = string.Empty;

    [MaxLength(120)]
    [Required]
    public string Location { get; set; } = string.Empty;

    [MaxLength(200)]
    [Required]
    public string PreferredRegion { get; set; } = string.Empty;

    [MaxLength(600)]
    [Required]
    public string Bio { get; set; } = string.Empty;
}

public sealed class AdminOrderStatusInputModel
{
    [Required]
    public int OrderId { get; set; }

    [MaxLength(60)]
    [Required]
    public string Status { get; set; } = string.Empty;

    [MaxLength(120)]
    [Required]
    public string ShipmentStatus { get; set; } = string.Empty;

    [MaxLength(300)]
    [Required]
    public string TimelineTitle { get; set; } = string.Empty;

    [MaxLength(600)]
    [Required]
    public string TimelineDescription { get; set; } = string.Empty;
}

public sealed class AdminPaymentSettingsInputModel
{
    public int Id { get; set; }

    [MaxLength(160)]
    [Required]
    public string PaymentInstructionTitle { get; set; } = string.Empty;

    [MaxLength(1500)]
    [Required]
    public string PaymentInstructionText { get; set; } = string.Empty;

    [MaxLength(160)]
    [Required]
    public string AccountTitle { get; set; } = string.Empty;

    [MaxLength(100)]
    [Required]
    public string AccountNumber { get; set; } = string.Empty;

    [MaxLength(160)]
    [Required]
    public string BankName { get; set; } = string.Empty;

    [MaxLength(800)]
    [Required]
    public string TransferNote { get; set; } = string.Empty;

    [MaxLength(800)]
    [Required]
    public string OrderConfirmationNote { get; set; } = string.Empty;

    [EmailAddress]
    [MaxLength(160)]
    [Required]
    public string SupportEmail { get; set; } = string.Empty;

    [MaxLength(40)]
    [Required]
    public string SupportPhone { get; set; } = string.Empty;
}

public sealed class AdminSeoSettingInputModel
{
    [MaxLength(160)]
    [Required]
    public string PageKey { get; set; } = string.Empty;

    [MaxLength(160)]
    public string MetaTitle { get; set; } = string.Empty;

    [MaxLength(320)]
    public string MetaDescription { get; set; } = string.Empty;

    [MaxLength(500)]
    public string MetaKeywords { get; set; } = string.Empty;
}
