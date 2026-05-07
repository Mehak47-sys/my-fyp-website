using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MhkSurginova.Web.Models.Domain;
using MhkSurginova.Web.Models.Identity;

namespace MhkSurginova.Web.Data;

public static class IdentitySeedData
{
    public const string AdminRole = "Admin";
    public const string CustomerRole = "Customer";
    public const string AdminEmail = "mhksurginova+admin@gmail.com";
    public const string CustomerEmail = "mhksurginova@gmail.com";
    public const string LegacyCustomerEmail = "mhksurginova+customer@gmail.com";
    public const string AdminPassword = "MHKSurginova05";
    public const string AdminUserName = "admin.mhksurginova";
    public const string CustomerUserName = "customer.mhksurginova";

    public static async Task EnsureSeededAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var dbContext = services.GetRequiredService<AppDbContext>();

        await EnsureRoleAsync(roleManager, AdminRole);
        await EnsureRoleAsync(roleManager, CustomerRole);

        var adminUser = await EnsureUserAsync(
            userManager,
            AdminUserName,
            AdminEmail,
            AdminPassword,
            "MHK Surginova Admin",
            AdminRole,
            cancellationToken);

        var customerUser = await EnsureUserAsync(
            userManager,
            CustomerUserName,
            CustomerEmail,
            null,
            "MHK Surginova Customer",
            CustomerRole,
            cancellationToken);

        await EnsureStarterNotificationsAsync(dbContext, adminUser, customerUser, cancellationToken);
        await EnsureStarterReviewAsync(dbContext, customerUser, cancellationToken);
    }

    private static async Task EnsureRoleAsync(RoleManager<IdentityRole> roleManager, string roleName)
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            await roleManager.CreateAsync(new IdentityRole(roleName));
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string userName,
        string email,
        string? password,
        string fullName,
        string roleName,
        CancellationToken cancellationToken)
    {
        _ = cancellationToken;

        var user = await userManager.Users.SingleOrDefaultAsync(currentUser => currentUser.UserName == userName, cancellationToken);
        if (user is null && roleName == CustomerRole)
        {
            user = await userManager.Users.SingleOrDefaultAsync(currentUser => currentUser.Email == LegacyCustomerEmail, cancellationToken);
            if (user is not null)
            {
                user.UserName = userName;
                user.Email = email;
                user.NormalizedUserName = userManager.NormalizeName(userName);
                user.NormalizedEmail = userManager.NormalizeEmail(email);
                var updateResult = await userManager.UpdateAsync(user);
                if (!updateResult.Succeeded)
                {
                    var errors = string.Join("; ", updateResult.Errors.Select(error => error.Description));
                    throw new InvalidOperationException($"Unable to migrate the legacy customer account: {errors}");
                }
            }
        }

        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = userName,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName,
                Role = roleName
            };

            var createResult = string.IsNullOrWhiteSpace(password)
                ? await userManager.CreateAsync(user)
                : await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                var errors = string.Join("; ", createResult.Errors.Select(error => error.Description));
                throw new InvalidOperationException($"Unable to seed identity user `{email}`: {errors}");
            }
        }
        else
        {
            var requiresUpdate = false;

            if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
            {
                user.Email = email;
                user.NormalizedEmail = userManager.NormalizeEmail(email);
                requiresUpdate = true;
            }

            if (!string.Equals(user.UserName, userName, StringComparison.OrdinalIgnoreCase))
            {
                user.UserName = userName;
                user.NormalizedUserName = userManager.NormalizeName(userName);
                requiresUpdate = true;
            }

            if (!string.Equals(user.FullName, fullName, StringComparison.Ordinal))
            {
                user.FullName = fullName;
                requiresUpdate = true;
            }

            if (!string.Equals(user.Role, roleName, StringComparison.Ordinal))
            {
                user.Role = roleName;
                requiresUpdate = true;
            }

            if (requiresUpdate)
            {
                var updateResult = await userManager.UpdateAsync(user);
                if (!updateResult.Succeeded)
                {
                    var errors = string.Join("; ", updateResult.Errors.Select(error => error.Description));
                    throw new InvalidOperationException($"Unable to update identity user `{email}`: {errors}");
                }
            }
        }

        if (!await userManager.IsInRoleAsync(user, roleName))
        {
            await userManager.AddToRoleAsync(user, roleName);
        }

        return user;
    }

    private static async Task EnsureStarterNotificationsAsync(
        AppDbContext dbContext,
        ApplicationUser adminUser,
        ApplicationUser customerUser,
        CancellationToken cancellationToken)
    {
        if (await dbContext.Notifications.AnyAsync(cancellationToken))
        {
            return;
        }

        dbContext.Notifications.AddRange(
            new Notification
            {
                UserId = adminUser.Id,
                Audience = AdminRole,
                Type = "System",
                Title = "Admin workspace ready",
                Message = "Products, categories, orders, reviews, payment settings, and notifications are connected for MHK Surginova.",
                LinkPath = "/admin"
            },
            new Notification
            {
                UserId = customerUser.Id,
                Audience = CustomerRole,
                Type = "System",
                Title = "Customer dashboard ready",
                Message = "Your account can browse products, place orders, submit reviews, and track fulfillment from one dashboard.",
                LinkPath = "/User/Dashboard"
            });

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task EnsureStarterReviewAsync(
        AppDbContext dbContext,
        ApplicationUser customerUser,
        CancellationToken cancellationToken)
    {
        if (await dbContext.Reviews.AnyAsync(cancellationToken))
        {
            return;
        }

        var product = await dbContext.Products.OrderBy(product => product.Id).FirstAsync(cancellationToken);
        var review = new Review
        {
            ProductId = product.Id,
            CustomerId = customerUser.Id,
            CustomerName = customerUser.FullName,
            Rating = 5,
            Title = "Sterile finish and dependable handling",
            Comment = "The instrument arrived cleanly packed, the finish was excellent, and the balance was exactly what our theatre team expected.",
            Status = "Approved",
            CreatedAtUtc = DateTimeOffset.UtcNow.AddDays(-4),
            ModeratedAtUtc = DateTimeOffset.UtcNow.AddDays(-3)
        };

        dbContext.Reviews.Add(review);
        await dbContext.SaveChangesAsync(cancellationToken);

        dbContext.Notifications.Add(new Notification
        {
            Audience = AdminRole,
            Type = "Review",
            Title = "Sample review imported",
            Message = $"A reusable approved review was added for {product.Name} to validate product detail review rendering.",
            LinkPath = "/admin/notifications",
            ReviewId = review.Id
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
