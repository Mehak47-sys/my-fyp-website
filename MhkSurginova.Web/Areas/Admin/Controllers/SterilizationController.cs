using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = IdentitySeedData.AdminRole)]
public sealed class SterilizationController(IOperationsService operationsService) : Controller
{
    [HttpGet("/admin/sterilization")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await operationsService.GetSterilizationAsync(cancellationToken));
}
