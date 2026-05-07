using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = IdentitySeedData.AdminRole)]
public sealed class ProcurementController(IOperationsService operationsService) : Controller
{
    [HttpGet("/admin/procurement")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await operationsService.GetProcurementAsync(cancellationToken));
}
