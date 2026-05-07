using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using MhkSurginova.Web.Models.Domain;
using MhkSurginova.Web.Models.System;
using MhkSurginova.Web.Models.ViewModels;

namespace MhkSurginova.Web.Services;

public interface INavigationService
{
    Task<PublicNavigationViewModel> GetPublicNavigationAsync(ClaimsPrincipal user, string currentPath, CancellationToken cancellationToken = default);

    IReadOnlyList<AdminNavigationItemViewModel> GetAdminNavigation(string currentPath);

    Task<PageMapViewModel> GetPageMapAsync(CancellationToken cancellationToken = default);
}

public interface IFaqChatService
{
    Task<FaqChatbotViewModel> GetViewModelAsync(CancellationToken cancellationToken = default);

    Task<FaqChatbotQuestionSetViewModel?> GetQuestionSetAsync(string languageKey, CancellationToken cancellationToken = default);
}

public interface ICatalogService
{
    Task<HomeIndexViewModel> GetHomeAsync(CancellationToken cancellationToken = default);

    Task<CategoriesIndexViewModel> GetCategoriesAsync(CancellationToken cancellationToken = default);

    Task<CategoryPageViewModel?> GetCategoryAsync(string routeKey, CancellationToken cancellationToken = default);

    Task<ProductCatalogViewModel> GetCatalogAsync(ProductCatalogQueryViewModel query, CancellationToken cancellationToken = default);

    Task<ProductDetailsViewModel?> GetProductDetailsAsync(string slug, ClaimsPrincipal user, CancellationToken cancellationToken = default);

    Task<ProductDetailsViewModel?> GetProductDetailsByIdAsync(int id, ClaimsPrincipal user, CancellationToken cancellationToken = default);
}

public interface ICartService
{
    Task AddAsync(int productId, int quantity = 1, CancellationToken cancellationToken = default);

    Task BuyNowAsync(int productId, int quantity = 1, CancellationToken cancellationToken = default);

    Task UpdateAsync(int productId, int quantity, CancellationToken cancellationToken = default);

    Task RemoveAsync(int productId, CancellationToken cancellationToken = default);

    Task ClearAsync(CancellationToken cancellationToken = default);

    Task<int> GetCountAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CartLineViewModel>> GetLinesAsync(CancellationToken cancellationToken = default);

    Task<OrderSummaryViewModel> GetSummaryAsync(CancellationToken cancellationToken = default);

    Task<CartPageViewModel> GetCartPageAsync(CancellationToken cancellationToken = default);
}

public interface IOrderService
{
    Task<CheckoutPageViewModel> GetCheckoutPageAsync(ClaimsPrincipal user, CheckoutInputModel? input = null, CancellationToken cancellationToken = default);

    Task<OrderConfirmationViewModel> PlaceOrderAsync(ClaimsPrincipal user, CheckoutInputModel input, CancellationToken cancellationToken = default);

    Task<CustomerOrdersViewModel> GetCustomerOrdersAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default);

    Task<TrackedOrderViewModel?> GetCustomerOrderAsync(ClaimsPrincipal user, int orderId, CancellationToken cancellationToken = default);

    Task<TrackOrderLookupViewModel> GetTrackingAsync(string? trackingNumber, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TrackedOrderViewModel>> GetRecentOrdersAsync(string? customerId = null, int take = 3, CancellationToken cancellationToken = default);
}

public interface IReviewService
{
    Task SubmitAsync(ClaimsPrincipal user, ReviewInputModel input, CancellationToken cancellationToken = default);

    Task ModerateAsync(int reviewId, string status, CancellationToken cancellationToken = default);
}

public interface INotificationService
{
    Task NotifyAdminAsync(string type, string title, string message, string linkPath, int? orderId = null, int? reviewId = null, CancellationToken cancellationToken = default);

    Task NotifyUserAsync(string userId, string type, string title, string message, string linkPath, int? orderId = null, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<NotificationItemViewModel>> GetCustomerNotificationsAsync(ClaimsPrincipal user, int take = 6, CancellationToken cancellationToken = default);

    Task<AdminNotificationsViewModel> GetAdminNotificationsAsync(CancellationToken cancellationToken = default);

    Task MarkReadAsync(int id, CancellationToken cancellationToken = default);
}

public interface IPaymentSettingsService
{
    Task<PaymentInstructionsViewModel> GetCurrentAsync(CancellationToken cancellationToken = default);

    Task<PaymentSettingsViewModel> GetAdminViewAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(AdminPaymentSettingsInputModel input, CancellationToken cancellationToken = default);
}

public interface ISeoService
{
    string ResolvePageKey(HttpContext httpContext, ViewDataDictionary viewData);

    Task<SeoSetting?> GetByPageKeyAsync(string? pageKey, CancellationToken cancellationToken = default);

    Task<SeoSettingsViewModel> GetAdminViewAsync(
        string? selectedPageKey = null,
        AdminSeoSettingInputModel? input = null,
        CancellationToken cancellationToken = default);

    Task SaveAsync(AdminSeoSettingInputModel input, CancellationToken cancellationToken = default);
}

public interface IEmailService
{
    Task SendAsync(string toAddress, string subject, string htmlBody, CancellationToken cancellationToken = default);
}

public interface IOperationsService
{
    Task<InfoPageViewModel> GetProcurementAsync(CancellationToken cancellationToken = default);

    Task<InfoPageViewModel> GetSterilizationAsync(CancellationToken cancellationToken = default);

    Task<InfoPageViewModel> GetLogisticsAsync(CancellationToken cancellationToken = default);

    Task<InfoPageViewModel> GetAnalyticsAsync(CancellationToken cancellationToken = default);
}

public interface IAdminService
{
    Task<AdminDashboardViewModel> GetDashboardAsync(CancellationToken cancellationToken = default);

    Task<AdminProductsViewModel> GetProductsAsync(CancellationToken cancellationToken = default);

    Task<ProductEditorViewModel> GetProductEditorAsync(int? id, CancellationToken cancellationToken = default);

    Task<int> SaveProductAsync(AdminProductInputModel input, CancellationToken cancellationToken = default);

    Task DeleteProductAsync(int id, CancellationToken cancellationToken = default);

    Task<CategoriesViewModel> GetCategoriesAsync(int? editId = null, CancellationToken cancellationToken = default);

    Task SaveCategoryAsync(AdminCategoryInputModel input, CancellationToken cancellationToken = default);

    Task DeleteCategoryAsync(int id, CancellationToken cancellationToken = default);

    Task<OrdersViewModel> GetOrdersAsync(CancellationToken cancellationToken = default);

    Task<AdminOrderDetailsViewModel?> GetOrderDetailsAsync(int id, CancellationToken cancellationToken = default);

    Task UpdateOrderStatusAsync(AdminOrderStatusInputModel input, CancellationToken cancellationToken = default);

    Task<ReturnsViewModel> GetReturnsAsync(CancellationToken cancellationToken = default);

    Task ResolveReturnAsync(int id, CancellationToken cancellationToken = default);

    Task<InventoryViewModel> GetInventoryAsync(CancellationToken cancellationToken = default);

    Task<AdminAnalyticsViewModel> GetAnalyticsAsync(CancellationToken cancellationToken = default);

    Task<ProfileViewModel> GetProfileAsync(CancellationToken cancellationToken = default);

    Task SaveProfileAsync(AdminProfileInputModel input, CancellationToken cancellationToken = default);
}

public interface ISiteValidationOrchestrator
{
    Task<ValidationDashboardViewModel> BuildReportAsync(CancellationToken cancellationToken = default);
}
