using Microsoft.AspNetCore.Mvc;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.ViewModels;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Controllers;

public sealed class CheckoutController(ICartService cartService, IOrderService orderService) : Controller
{
    [HttpGet("/Checkout")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await orderService.GetCheckoutPageAsync(User, cancellationToken: cancellationToken));

    [HttpPost("/Checkout")]
    public async Task<IActionResult> Index([Bind(Prefix = "Checkout")] CheckoutInputModel input, CancellationToken cancellationToken)
    {
        var cartLines = await cartService.GetLinesAsync(cancellationToken);
        if (cartLines.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "Add at least one product to continue with checkout.");
        }

        if (User.Identity?.IsAuthenticated != true)
        {
            TempData["FlashMessage"] = "Please sign in to complete checkout.";
            TempData["FlashTone"] = "warning";
            return Redirect($"/Account/Login?returnUrl=%2FCheckout");
        }

        if (!User.IsInRole(IdentitySeedData.CustomerRole))
        {
            ModelState.AddModelError(string.Empty, "A customer account is required to complete checkout.");
            return View(await orderService.GetCheckoutPageAsync(User, input, cancellationToken));
        }

        if (!ModelState.IsValid)
        {
            return View(await orderService.GetCheckoutPageAsync(User, input, cancellationToken));
        }

        var confirmation = await orderService.PlaceOrderAsync(User, input, cancellationToken);
        return View("Confirmation", confirmation);
    }
}
