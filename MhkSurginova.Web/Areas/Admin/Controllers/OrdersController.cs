using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.ViewModels;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = IdentitySeedData.AdminRole)]
public sealed class OrdersController(IAdminService adminService) : Controller
{
    [HttpGet("/admin/orders")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await adminService.GetOrdersAsync(cancellationToken));

    [HttpGet("/admin/orders/{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var model = await adminService.GetOrderDetailsAsync(id, cancellationToken);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost("/admin/orders/status")]
    public async Task<IActionResult> UpdateStatus(AdminOrderStatusInputModel input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["FlashMessage"] = "Please complete all order status fields.";
            TempData["FlashTone"] = "warning";
            return RedirectToAction(nameof(Details), new { id = input.OrderId });
        }

        await adminService.UpdateOrderStatusAsync(input, cancellationToken);
        TempData["FlashMessage"] = "Order status updated.";
        TempData["FlashTone"] = "success";
        return RedirectToAction(nameof(Details), new { id = input.OrderId });
    }
}
