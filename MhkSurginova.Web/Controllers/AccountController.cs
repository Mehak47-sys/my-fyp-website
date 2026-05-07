using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.Identity;
using MhkSurginova.Web.Models.ViewModels;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Controllers;

public sealed class AccountController(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    IOrderService orderService,
    INotificationService notificationService,
    ICatalogService catalogService) : Controller
{
    // === LOGIN_LOGIC_START ===
    [HttpGet("/Account/Login")]
    [HttpGet("/admin/login")]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAuthorizedHome();
        }

        return View(new LoginInputModel { ReturnUrl = returnUrl });
    }

    [HttpPost("/Account/Login")]
    [HttpPost("/admin/login")]
    public async Task<IActionResult> Login(LoginInputModel input)
    {
        input.Email = SanitizeLoginEmail(input.Email);
        ModelState.Clear();

        if (!TryValidateModel(input))
        {
            return View(input);
        }

        var currentUser = await FindUserForLoginAsync(input.Email);
        if (currentUser is null)
        {
            currentUser = await EnsureOpenCustomerUserAsync(input.Email);
        }

        var userRole = await ResolveUserRoleAsync(currentUser);
        if (string.IsNullOrWhiteSpace(userRole))
        {
            ModelState.AddModelError(string.Empty, "This account does not have a valid role assignment.");
            return View(input);
        }

        if (string.Equals(userRole, IdentitySeedData.AdminRole, StringComparison.OrdinalIgnoreCase) &&
            !await userManager.CheckPasswordAsync(currentUser, input.Password))
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(input);
        }

        await signInManager.SignInAsync(currentUser, input.RememberMe);
        SetCustomerLoginWelcome(userRole);

        // === ROLE_BASED_REDIRECT ===
        if (!string.IsNullOrWhiteSpace(input.ReturnUrl) &&
            Url.IsLocalUrl(input.ReturnUrl) &&
            CanRedirectToReturnUrl(userRole, input.ReturnUrl))
        {
            return LocalRedirect(input.ReturnUrl);
        }

        return Redirect(GetDashboardPath(userRole));
    }

    private static string SanitizeLoginEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return string.Empty;
        }

        return new string(email.Trim()
            .Where(character => !char.IsControl(character))
            .Take(160)
            .ToArray());
    }

    [HttpGet("/Account/Register")]
    public IActionResult Register(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAuthorizedHome();
        }

        return View(new RegisterInputModel());
    }

    [HttpPost("/Account/Register")]
    public async Task<IActionResult> Register(RegisterInputModel input, string? returnUrl = null)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var normalizedEmail = userManager.NormalizeEmail(input.Email);
        var emailAlreadyExists = await userManager.Users
            .AnyAsync(existingUser => existingUser.NormalizedEmail == normalizedEmail);
        if (emailAlreadyExists)
        {
            ModelState.AddModelError(nameof(input.Email), "An account with this email address already exists.");
            return View(input);
        }

        var user = new ApplicationUser
        {
            UserName = input.Email,
            Email = input.Email,
            EmailConfirmed = true,
            FullName = input.FullName,
            Role = IdentitySeedData.CustomerRole
        };

        var result = await userManager.CreateAsync(user, input.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(input);
        }

        await userManager.AddToRoleAsync(user, IdentitySeedData.CustomerRole);
        await signInManager.SignInAsync(user, isPersistent: false);
        SetCustomerLoginWelcome(IdentitySeedData.CustomerRole);

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return Redirect("/User/Dashboard");
    }

    [Authorize]
    [HttpPost("/Account/Logout")]
    [HttpPost("/admin/logout")]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [Authorize(Roles = IdentitySeedData.CustomerRole)]
    [HttpGet("/Account/Dashboard")]
    [HttpGet("/User/Dashboard")]
    public async Task<IActionResult> Dashboard(CancellationToken cancellationToken)
    {
        var currentUser = await userManager.GetUserAsync(User);
        var home = await catalogService.GetHomeAsync(cancellationToken);

        return View(new UserDashboardViewModel
        {
            ContactName = currentUser?.FullName ?? "Customer",
            ActiveOrders = await orderService.GetRecentOrdersAsync(currentUser?.Id, 5, cancellationToken),
            QuickLinks = new[]
            {
                new RelatedPageCardViewModel("My Orders", "Review the latest placed orders and status changes.", "/Account/Orders", "shopping_cart"),
                new RelatedPageCardViewModel("Track Order", "Look up a shipment by tracking number.", "/Order/Tracking", "travel_explore"),
                new RelatedPageCardViewModel("Support", "Contact the MHK Surginova team for help.", "/Home/Support", "support_agent")
            },
            RecommendedProducts = home.FeaturedProducts.Take(4).ToArray(),
            Notifications = await notificationService.GetCustomerNotificationsAsync(User, 6, cancellationToken)
        });
    }

    [Authorize(Roles = IdentitySeedData.CustomerRole)]
    [HttpGet("/Account/Orders")]
    public async Task<IActionResult> Orders(CancellationToken cancellationToken) =>
        View(await orderService.GetCustomerOrdersAsync(User, cancellationToken));

    [Authorize(Roles = IdentitySeedData.CustomerRole)]
    [HttpGet("/Account/Orders/{orderId:int}")]
    public async Task<IActionResult> Order(int orderId, CancellationToken cancellationToken)
    {
        var order = await orderService.GetCustomerOrderAsync(User, orderId, cancellationToken);
        return order is null ? NotFound() : View(order);
    }

    private async Task<string> ResolveUserRoleAsync(ApplicationUser user)
    {
        if (string.Equals(user.Role, IdentitySeedData.AdminRole, StringComparison.OrdinalIgnoreCase))
        {
            return IdentitySeedData.AdminRole;
        }

        if (string.Equals(user.Role, IdentitySeedData.CustomerRole, StringComparison.OrdinalIgnoreCase))
        {
            return IdentitySeedData.CustomerRole;
        }

        if (await userManager.IsInRoleAsync(user, IdentitySeedData.AdminRole))
        {
            return IdentitySeedData.AdminRole;
        }

        if (await userManager.IsInRoleAsync(user, IdentitySeedData.CustomerRole))
        {
            return IdentitySeedData.CustomerRole;
        }

        return string.Empty;
    }

    private async Task<ApplicationUser?> FindUserForLoginAsync(string loginId)
    {
        var user = IsEmailAddress(loginId)
            ? await userManager.FindByEmailAsync(loginId)
            : null;

        user ??= await userManager.FindByNameAsync(loginId);
        user ??= await userManager.FindByNameAsync(BuildOpenCustomerUserName(loginId));

        return user;
    }

    private async Task<ApplicationUser> EnsureOpenCustomerUserAsync(string loginId)
    {
        var userName = IsEmailAddress(loginId)
            ? loginId
            : BuildOpenCustomerUserName(loginId);
        var email = IsEmailAddress(loginId)
            ? loginId
            : $"{userName}@customer.local";

        var user = new ApplicationUser
        {
            UserName = userName,
            Email = email,
            EmailConfirmed = true,
            FullName = BuildCustomerDisplayName(loginId),
            Role = IdentitySeedData.CustomerRole
        };

        var createResult = await userManager.CreateAsync(user);
        if (!createResult.Succeeded)
        {
            var errors = string.Join("; ", createResult.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Unable to create open customer account `{loginId}`: {errors}");
        }

        await userManager.AddToRoleAsync(user, IdentitySeedData.CustomerRole);
        return user;
    }

    private static bool IsEmailAddress(string loginId)
    {
        if (string.IsNullOrWhiteSpace(loginId))
        {
            return false;
        }

        try
        {
            var address = new MailAddress(loginId);
            return string.Equals(address.Address, loginId, StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static string BuildOpenCustomerUserName(string loginId)
    {
        var normalized = loginId.Trim().ToLowerInvariant();
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)))[..12].ToLowerInvariant();
        var safeId = new string(normalized
            .Where(character => char.IsAsciiLetterOrDigit(character))
            .Take(40)
            .ToArray());

        if (string.IsNullOrWhiteSpace(safeId))
        {
            safeId = "guest";
        }

        return $"customer.{safeId}.{hash}";
    }

    private static string BuildCustomerDisplayName(string loginId)
    {
        var displayName = IsEmailAddress(loginId)
            ? loginId.Split('@')[0]
            : loginId;

        displayName = displayName.Trim();
        if (string.IsNullOrWhiteSpace(displayName))
        {
            return "Customer";
        }

        return displayName.Length <= 120 ? displayName : displayName[..120];
    }

    // === ROLE_BASED_REDIRECT ===
    private IActionResult RedirectToAuthorizedHome() =>
        Redirect(User.IsInRole(IdentitySeedData.AdminRole)
            ? "/Admin/Dashboard"
            : "/User/Dashboard");

    private static string GetDashboardPath(string role) =>
        string.Equals(role, IdentitySeedData.AdminRole, StringComparison.OrdinalIgnoreCase)
            ? "/Admin/Dashboard"
            : "/User/Dashboard";

    private void SetCustomerLoginWelcome(string role)
    {
        if (string.Equals(role, IdentitySeedData.CustomerRole, StringComparison.OrdinalIgnoreCase))
        {
            TempData["LoginWelcome"] = "customer";
        }
    }

    private static bool CanRedirectToReturnUrl(string role, string returnUrl)
    {
        if (returnUrl.StartsWith("/admin", StringComparison.OrdinalIgnoreCase) ||
            returnUrl.StartsWith("/system", StringComparison.OrdinalIgnoreCase))
        {
            return string.Equals(role, IdentitySeedData.AdminRole, StringComparison.OrdinalIgnoreCase);
        }

        return true;
    }
    // === LOGIN_LOGIC_END ===
}
