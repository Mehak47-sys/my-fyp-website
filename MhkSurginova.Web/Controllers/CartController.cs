using Microsoft.AspNetCore.Mvc;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Controllers;

public sealed class CartController(ICartService cartService) : Controller
{
    [HttpGet("/Cart")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await cartService.GetCartPageAsync(cancellationToken));

    [HttpPost("/Cart/Add/{id:int}")]
    public async Task<IActionResult> Add(int id, int quantity = 1, string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        try
        {
            await cartService.AddAsync(id, quantity, cancellationToken);
            TempData["FlashMessage"] = "Product added to cart.";
            TempData["FlashTone"] = "success";
        }
        catch (InvalidOperationException exception)
        {
            TempData["FlashMessage"] = exception.Message;
            TempData["FlashTone"] = "warning";
        }

        return string.IsNullOrWhiteSpace(returnUrl)
            ? RedirectToAction(nameof(Index))
            : LocalRedirect(returnUrl);
    }

    [HttpPost("/Cart/BuyNow/{id:int}")]
    public async Task<IActionResult> BuyNow(int id, int quantity = 1, CancellationToken cancellationToken = default)
    {
        try
        {
            await cartService.BuyNowAsync(id, quantity, cancellationToken);
            TempData["FlashMessage"] = "Buy Now moved the selected product into checkout.";
            TempData["FlashTone"] = "info";
            return RedirectToAction("Index", "Checkout");
        }
        catch (InvalidOperationException exception)
        {
            TempData["FlashMessage"] = exception.Message;
            TempData["FlashTone"] = "warning";
            return RedirectToAction("Index", "Products");
        }
    }

    [HttpPost("/Cart/Update")]
    public async Task<IActionResult> Update(int productId, int quantity, CancellationToken cancellationToken)
    {
        await cartService.UpdateAsync(productId, quantity, cancellationToken);
        TempData["FlashMessage"] = "Cart quantities updated.";
        TempData["FlashTone"] = "info";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/Cart/Remove/{id:int}")]
    public async Task<IActionResult> Remove(int id, CancellationToken cancellationToken)
    {
        await cartService.RemoveAsync(id, cancellationToken);
        TempData["FlashMessage"] = "Product removed from cart.";
        TempData["FlashTone"] = "warning";
        return RedirectToAction(nameof(Index));
    }
}
