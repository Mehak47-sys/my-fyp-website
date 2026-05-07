using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.ViewModels;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = IdentitySeedData.AdminRole)]
public sealed class SettingsController(IPaymentSettingsService paymentSettingsService) : Controller
{
    [HttpGet("/admin/settings/payment")]
    public async Task<IActionResult> Payment(CancellationToken cancellationToken) =>
        View(await paymentSettingsService.GetAdminViewAsync(cancellationToken));

    [HttpPost("/admin/settings/payment")]
    public async Task<IActionResult> Payment(AdminPaymentSettingsInputModel input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(new PaymentSettingsViewModel { Input = input });
        }

        await paymentSettingsService.SaveAsync(input, cancellationToken);
        TempData["FlashMessage"] = "Payment settings updated.";
        TempData["FlashTone"] = "success";
        return RedirectToAction(nameof(Payment));
    }
}
