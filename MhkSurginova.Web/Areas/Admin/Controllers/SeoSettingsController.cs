using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.ViewModels;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = IdentitySeedData.AdminRole)]
public sealed class SeoSettingsController(ISeoService seoService) : Controller
{
    [HttpGet("/admin/seo-settings")]
    public async Task<IActionResult> Index(string? pageKey, CancellationToken cancellationToken) =>
        View(await seoService.GetAdminViewAsync(pageKey, cancellationToken: cancellationToken));

    [HttpPost("/admin/seo-settings")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(AdminSeoSettingInputModel input, CancellationToken cancellationToken)
    {
        input.PageKey = input.PageKey?.Trim() ?? string.Empty;
        input.MetaTitle = input.MetaTitle?.Trim() ?? string.Empty;
        input.MetaDescription = input.MetaDescription?.Trim() ?? string.Empty;
        input.MetaKeywords = input.MetaKeywords?.Trim() ?? string.Empty;

        if (!ModelState.IsValid)
        {
            return View(nameof(Index), await seoService.GetAdminViewAsync(input.PageKey, input, cancellationToken));
        }

        await seoService.SaveAsync(input, cancellationToken);
        TempData["FlashMessage"] = "SEO settings saved.";
        TempData["FlashTone"] = "success";

        return RedirectToAction(nameof(Index), new { pageKey = input.PageKey });
    }
}
