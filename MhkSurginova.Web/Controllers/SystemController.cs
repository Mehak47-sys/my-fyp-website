using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Controllers;

public sealed class SystemController(
    INavigationService navigationService,
    ISiteValidationOrchestrator validationOrchestrator) : Controller
{
    [Authorize(Roles = IdentitySeedData.AdminRole)]
    [HttpGet("/system/page-map")]
    public async Task<IActionResult> PageMap(CancellationToken cancellationToken) =>
        View(await navigationService.GetPageMapAsync(cancellationToken));

    [Authorize(Roles = IdentitySeedData.AdminRole)]
    [HttpGet("/system/validation")]
    public async Task<IActionResult> Validation(CancellationToken cancellationToken) =>
        View(await validationOrchestrator.BuildReportAsync(cancellationToken));

    [HttpGet("/Procurement")]
    public IActionResult ProcurementAlias() => Redirect("/admin/procurement");

    [HttpGet("/Sterilization")]
    public IActionResult SterilizationAlias() => Redirect("/admin/sterilization");
}
