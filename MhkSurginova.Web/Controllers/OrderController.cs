using Microsoft.AspNetCore.Mvc;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Controllers;

public sealed class OrderController(IOrderService orderService) : Controller
{
    [HttpGet("/Order/Tracking")]
    public async Task<IActionResult> Tracking(string? trackingNumber, bool checkoutComplete, CancellationToken cancellationToken)
    {
        ViewData["CheckoutComplete"] = checkoutComplete;
        return View(await orderService.GetTrackingAsync(trackingNumber, cancellationToken));
    }
}
