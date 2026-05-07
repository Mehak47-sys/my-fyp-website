using Microsoft.AspNetCore.Mvc;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Controllers;

public sealed class CategoriesController(ICatalogService catalogService) : Controller
{
    [HttpGet("/Categories")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await catalogService.GetCategoriesAsync(cancellationToken));

    [HttpGet("/Categories/{routeKey}")]
    public async Task<IActionResult> Details(string routeKey, CancellationToken cancellationToken)
    {
        var model = await catalogService.GetCategoryAsync(routeKey, cancellationToken);
        return model is null ? NotFound() : View(model);
    }
}
