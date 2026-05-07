using Microsoft.AspNetCore.Mvc;
using MhkSurginova.Web.Models.ViewModels;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Controllers;

public sealed class ProductController(ICatalogService catalogService) : Controller
{
    [HttpGet("/Product")]
    public async Task<IActionResult> Index([FromQuery] ProductCatalogQueryViewModel request, CancellationToken cancellationToken) =>
        View(await catalogService.GetCatalogAsync(request, cancellationToken));

    [HttpGet("/Product/Category/{routeKey}")]
    public async Task<IActionResult> Category(string routeKey, CancellationToken cancellationToken)
    {
        var model = await catalogService.GetCategoryAsync(routeKey, cancellationToken);
        return model is null ? NotFound() : View(model);
    }

    [HttpGet("/Product/Item/{slug}")]
    public async Task<IActionResult> Product(string slug, CancellationToken cancellationToken)
    {
        var model = await catalogService.GetProductDetailsAsync(slug, User, cancellationToken);
        return model is null ? NotFound() : View("Details", model);
    }

    [HttpGet("/Product/Item/{id:int}")]
    public async Task<IActionResult> ProductById(int id, CancellationToken cancellationToken)
    {
        var model = await catalogService.GetProductDetailsByIdAsync(id, User, cancellationToken);
        return model is null ? NotFound() : View("Details", model);
    }
}
