using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.ViewModels;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = IdentitySeedData.AdminRole)]
public sealed class CategoriesController(IAdminService adminService) : Controller
{
    [HttpGet("/admin/categories")]
    public async Task<IActionResult> Index(int? editId, CancellationToken cancellationToken) =>
        View(await adminService.GetCategoriesAsync(editId, cancellationToken));

    [HttpPost("/admin/categories")]
    public async Task<IActionResult> Index(
        [Bind(Prefix = "Editor")] AdminCategoryInputModel input,
        [FromForm(Name = "Editor.ImageFiles")] List<IFormFile>? imageFiles,
        [FromForm(Name = "Editor.VideoFile")] IFormFile? videoFile,
        CancellationToken cancellationToken)
    {
        input.ImageFiles = imageFiles ?? [];
        input.VideoFile = videoFile;

        if (!ModelState.IsValid)
        {
            var viewModel = await adminService.GetCategoriesAsync(input.Id, cancellationToken);
            return View(new CategoriesViewModel
            {
                Categories = viewModel.Categories,
                Editor = input
            });
        }

        try
        {
            await adminService.SaveCategoryAsync(input, cancellationToken);
            TempData["FlashMessage"] = input.Id.HasValue ? "Category updated successfully." : "Category created successfully.";
            TempData["FlashTone"] = "success";
            return RedirectToAction(nameof(Index), new { editId = input.Id });
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            var viewModel = await adminService.GetCategoriesAsync(input.Id, cancellationToken);
            return View(new CategoriesViewModel
            {
                Categories = viewModel.Categories,
                Editor = input
            });
        }
    }

    [HttpPost("/admin/categories/delete/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        try
        {
            await adminService.DeleteCategoryAsync(id, cancellationToken);
            TempData["FlashMessage"] = "Category deleted.";
            TempData["FlashTone"] = "warning";
        }
        catch (InvalidOperationException exception)
        {
            TempData["FlashMessage"] = exception.Message;
            TempData["FlashTone"] = "warning";
        }

        return RedirectToAction(nameof(Index));
    }
}
