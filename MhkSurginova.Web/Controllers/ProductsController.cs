using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.ViewModels;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Controllers;

public sealed class ProductsController(
    ICatalogService catalogService,
    IReviewService reviewService,
    AppDbContext dbContext) : Controller
{
    [HttpGet("/Products")]
    public async Task<IActionResult> Index([FromQuery] ProductCatalogQueryViewModel request, CancellationToken cancellationToken) =>
        View(await catalogService.GetCatalogAsync(request, cancellationToken));

    [HttpGet("/Products/{slug}")]
    public async Task<IActionResult> Details(string slug, CancellationToken cancellationToken)
    {
        var model = await catalogService.GetProductDetailsAsync(slug, User, cancellationToken);
        return model is null ? NotFound() : View(model);
    }

    [Authorize(Roles = IdentitySeedData.CustomerRole)]
    [HttpPost("/Products/{slug}/Reviews")]
    public async Task<IActionResult> SubmitReview(string slug, [Bind(Prefix = "ReviewForm")] ReviewInputModel input, CancellationToken cancellationToken)
    {
        var product = await dbContext.Products.SingleOrDefaultAsync(existingProduct => existingProduct.Slug == slug, cancellationToken);
        if (product is null)
        {
            return NotFound();
        }

        input.ProductId = product.Id;
        if (!ModelState.IsValid)
        {
            TempData["FlashMessage"] = "Please complete the review form before submitting.";
            TempData["FlashTone"] = "warning";
            return Redirect($"/Products/{slug}#reviews");
        }

        await reviewService.SubmitAsync(User, input, cancellationToken);
        TempData["FlashMessage"] = "Your review was submitted and is now awaiting moderation.";
        TempData["FlashTone"] = "success";
        return Redirect($"/Products/{slug}#reviews");
    }

    [HttpGet("/Product/{categoryName}")]
    public IActionResult LegacyCategory(string categoryName)
    {
        var normalized = categoryName switch
        {
            "General" => "General",
            "Orthopedic" => "Orthopedic",
            "Dental" => "Dental",
            "ENT" => "ENT",
            "Veterinary" => "Veterinary",
            _ => categoryName
        };

        return RedirectToAction("Details", "Categories", new { routeKey = normalized });
    }

    [HttpGet("/Products/Details/{id:int}")]
    [HttpGet("/Product/Details/{id:int}")]
    [HttpGet("/Products/{id:int}")]
    public async Task<IActionResult> DetailsById(int id, CancellationToken cancellationToken)
    {
        var model = await catalogService.GetProductDetailsByIdAsync(id, User, cancellationToken);

        return model is null ? NotFound() : View(nameof(Details), model);
    }
}
