using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = IdentitySeedData.AdminRole)]
public sealed class NotificationsController(
    INotificationService notificationService,
    IReviewService reviewService) : Controller
{
    [HttpGet("/admin/notifications")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await notificationService.GetAdminNotificationsAsync(cancellationToken));

    [HttpPost("/admin/notifications/{id:int}/read")]
    public async Task<IActionResult> MarkRead(int id, CancellationToken cancellationToken)
    {
        await notificationService.MarkReadAsync(id, cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/admin/notifications/reviews/{reviewId:int}")]
    public async Task<IActionResult> ModerateReview(int reviewId, string status, CancellationToken cancellationToken)
    {
        await reviewService.ModerateAsync(reviewId, status, cancellationToken);
        TempData["FlashMessage"] = $"Review marked as {status}.";
        TempData["FlashTone"] = "success";
        return RedirectToAction(nameof(Index));
    }
}
