using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = IdentitySeedData.AdminRole)]
public sealed class LogisticsController(IOperationsService operationsService) : Controller
{
    [HttpGet("/admin/logistics")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await operationsService.GetLogisticsAsync(cancellationToken));
}
