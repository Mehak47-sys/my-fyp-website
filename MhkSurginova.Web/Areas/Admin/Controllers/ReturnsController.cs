using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = IdentitySeedData.AdminRole)]
public sealed class ReturnsController(IAdminService adminService) : Controller
{
    [HttpGet("/admin/returns")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await adminService.GetReturnsAsync(cancellationToken));

    [HttpPost("/admin/returns/{id:int}/resolve")]
    public async Task<IActionResult> Resolve(int id, CancellationToken cancellationToken)
    {
        await adminService.ResolveReturnAsync(id, cancellationToken);
        TempData["FlashMessage"] = "Return request resolved.";
        TempData["FlashTone"] = "success";
        return RedirectToAction(nameof(Index));
    }
}
