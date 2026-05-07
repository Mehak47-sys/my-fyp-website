using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.Domain;
using MhkSurginova.Web.Models.ViewModels;

namespace MhkSurginova.Web.Services;

public sealed class NotificationService(AppDbContext dbContext) : INotificationService
{
    public async Task NotifyAdminAsync(
        string type,
        string title,
        string message,
        string linkPath,
        int? orderId = null,
        int? reviewId = null,
        CancellationToken cancellationToken = default)
    {
        dbContext.Notifications.Add(new Notification
        {
            Audience = "Admin",
            Type = type,
            Title = title,
            Message = message,
            LinkPath = linkPath,
            OrderId = orderId,
            ReviewId = reviewId
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task NotifyUserAsync(
        string userId,
        string type,
        string title,
        string message,
        string linkPath,
        int? orderId = null,
        CancellationToken cancellationToken = default)
    {
        dbContext.Notifications.Add(new Notification
        {
            UserId = userId,
            Audience = "Customer",
            Type = type,
            Title = title,
            Message = message,
            LinkPath = linkPath,
            OrderId = orderId
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<NotificationItemViewModel>> GetCustomerNotificationsAsync(
        ClaimsPrincipal user,
        int take = 6,
        CancellationToken cancellationToken = default)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Array.Empty<NotificationItemViewModel>();
        }

        var notifications = await dbContext.Notifications
            .Where(notification => notification.UserId == userId)
            .ToListAsync(cancellationToken);

        return notifications
            .OrderByDescending(notification => notification.CreatedAtUtc)
            .Take(take)
            .Select(notification => new NotificationItemViewModel(
                notification.Id,
                notification.Title,
                notification.Message,
                notification.Type,
                notification.LinkPath,
                notification.IsRead,
                notification.CreatedAtUtc))
            .ToArray();
    }

    public async Task<AdminNotificationsViewModel> GetAdminNotificationsAsync(CancellationToken cancellationToken = default)
    {
        var notifications = (await dbContext.Notifications
                .Where(notification => notification.Audience == "Admin")
                .ToListAsync(cancellationToken))
            .OrderByDescending(notification => notification.CreatedAtUtc)
            .ToList();

        return new AdminNotificationsViewModel
        {
            Metrics = new[]
            {
                new AdminMetricCardViewModel("notifications", "All Notifications", notifications.Count.ToString(), "Orders, reviews, and operational alerts are tracked here.", "primary"),
                new AdminMetricCardViewModel("mark_email_unread", "Unread", notifications.Count(notification => !notification.IsRead).ToString(), "Unread alerts stay visible until acknowledged.", "warning"),
                new AdminMetricCardViewModel("reviews", "Review Alerts", notifications.Count(notification => notification.Type == "Review").ToString(), "Pending review moderation arrives here automatically.", "accent")
            },
            Notifications = notifications
                .Select(notification => new AdminNotificationRowViewModel(
                    notification.Id,
                    notification.Type,
                    notification.Title,
                    notification.Message,
                    notification.LinkPath,
                    notification.IsRead,
                    notification.CreatedAtUtc,
                    notification.ReviewId))
                .ToArray()
        };
    }

    public async Task MarkReadAsync(int id, CancellationToken cancellationToken = default)
    {
        var notification = await dbContext.Notifications.FindAsync([id], cancellationToken);
        if (notification is null || notification.IsRead)
        {
            return;
        }

        notification.IsRead = true;
        notification.ReadAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
