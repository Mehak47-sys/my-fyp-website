using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Controllers;

[Authorize(Roles = IdentitySeedData.AdminRole)]
public sealed class AdminController(IAdminService adminService) : Controller
{
    [HttpGet("/Admin", Order = -1)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View("~/Areas/Admin/Views/Dashboard/Index.cshtml", await adminService.GetDashboardAsync(cancellationToken));
}
