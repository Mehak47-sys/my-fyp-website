using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = IdentitySeedData.AdminRole)]
public sealed class AnalyticsController(
    IAdminService adminService,
    IOperationsService operationsService) : Controller
{
    [HttpGet("/admin/analytics")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        ViewData["OperationsSummary"] = await operationsService.GetAnalyticsAsync(cancellationToken);
        return View(await adminService.GetAnalyticsAsync(cancellationToken));
    }
}
