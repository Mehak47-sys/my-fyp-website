using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.Domain;
using MhkSurginova.Web.Models.Identity;
using MhkSurginova.Web.Models.ViewModels;

namespace MhkSurginova.Web.Services;

public sealed class ReviewService(
    AppDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    INotificationService notificationService,
    IEmailService emailService) : IReviewService
{
    public async Task SubmitAsync(ClaimsPrincipal user, ReviewInputModel input, CancellationToken cancellationToken = default)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new InvalidOperationException("A signed-in customer account is required to submit a review.");
        }

        var customer = await userManager.Users.SingleAsync(existingUser => existingUser.Id == userId, cancellationToken);
        var product = await dbContext.Products.SingleAsync(existingProduct => existingProduct.Id == input.ProductId, cancellationToken);

        var review = new Review
        {
            ProductId = product.Id,
            CustomerId = customer.Id,
            CustomerName = customer.FullName,
            Rating = input.Rating,
            Title = input.Title,
            Comment = input.Comment,
            Status = "Pending",
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.Reviews.Add(review);
        await dbContext.SaveChangesAsync(cancellationToken);

        await notificationService.NotifyAdminAsync(
            "Review",
            $"New review for {product.Name}",
            $"{customer.FullName} submitted a review that is awaiting moderation.",
            "/admin/notifications",
            reviewId: review.Id,
            cancellationToken: cancellationToken);

        await emailService.SendAsync(
            IdentitySeedData.AdminEmail,
            $"Review moderation needed for {product.Name}",
            $"<p>{customer.FullName} submitted a new review for <strong>{product.Name}</strong>.</p><p>Please review it in the admin notification center.</p>",
            cancellationToken);
    }

    public async Task ModerateAsync(int reviewId, string status, CancellationToken cancellationToken = default)
    {
        var review = await dbContext.Reviews.FindAsync([reviewId], cancellationToken);
        if (review is null)
        {
            return;
        }

        review.Status = status;
        review.ModeratedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
