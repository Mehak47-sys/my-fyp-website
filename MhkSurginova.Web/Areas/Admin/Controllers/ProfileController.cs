using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.ViewModels;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = IdentitySeedData.AdminRole)]
public sealed class ProfileController(IAdminService adminService) : Controller
{
    [HttpGet("/admin/profile")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await adminService.GetProfileAsync(cancellationToken));

    [HttpPost("/admin/profile")]
    public async Task<IActionResult> Index(AdminProfileInputModel input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            var viewModel = await adminService.GetProfileAsync(cancellationToken);
            return View(new ProfileViewModel
            {
                Metrics = viewModel.Metrics,
                Input = input
            });
        }

        await adminService.SaveProfileAsync(input, cancellationToken);
        TempData["FlashMessage"] = "Profile saved.";
        TempData["FlashTone"] = "success";
        return RedirectToAction(nameof(Index));
    }
}
