using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = IdentitySeedData.AdminRole)]
public sealed class DashboardController(IAdminService adminService) : Controller
{
    [HttpGet("/admin")]
    [HttpGet("/admin/dashboard")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await adminService.GetDashboardAsync(cancellationToken));
}
