using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.ViewModels;
using MhkSurginova.Web.Services;

namespace MhkSurginova.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = IdentitySeedData.AdminRole)]
public sealed class ProductsController(IAdminService adminService, IWebHostEnvironment webHostEnvironment) : Controller
{
    private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg",
        ".jpeg",
        ".png",
        ".webp",
        ".gif"
    };

    private static readonly HashSet<string> AllowedVideoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4",
        ".webm",
        ".ogg",
        ".m4v",
        ".mov"
    };

    [HttpGet("/admin/products")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await adminService.GetProductsAsync(cancellationToken));

    [HttpGet("/admin/products/edit/{id?}")]
    [HttpGet("/Admin/ProductEditor")]
    public async Task<IActionResult> Edit(int? id, CancellationToken cancellationToken) =>
        View(await adminService.GetProductEditorAsync(id, cancellationToken));

    [HttpPost("/admin/products/edit/{id?}")]
    [HttpPost("/Admin/ProductEditor")]
    public async Task<IActionResult> Edit(
        [Bind(Prefix = "Input")] AdminProductInputModel input,
        [FromForm(Name = "Input.ImageFiles")] List<IFormFile>? imageFiles,
        [FromForm(Name = "Input.VideoFile")] IFormFile? videoFile,
        [FromForm(Name = "VideoFile")] IFormFile? standaloneVideoFile,
        [FromForm(Name = "Input.RemovedMediaUrls")] List<string>? removedMediaUrls,
        CancellationToken cancellationToken)
    {
        input.ImageFiles = imageFiles ?? [];
        input.VideoFile = videoFile ?? standaloneVideoFile;
        input.RemovedMediaUrls = removedMediaUrls ?? [];

        if (input.RemovedMediaUrls.Count > 0)
        {
            input.ImageUrl = RemoveMedia(input.ImageUrl, input.RemovedMediaUrls);
            input.VideoUrl = RemoveMedia(input.VideoUrl, input.RemovedMediaUrls);
            ModelState.Remove("Input.ImageUrl");
            ModelState.Remove("Input.VideoUrl");
        }

        var uploadedImages = new List<string>();
        foreach (var imageFile in input.ImageFiles.Where(file => file.Length > 0))
        {
            var imageFileName = await SaveImageAsync(imageFile, cancellationToken);
            if (imageFileName is null)
            {
                ModelState.AddModelError("Input.ImageFiles", "Please upload valid image files.");
            }
            else
            {
                uploadedImages.Add(imageFileName);
            }
        }

        if (uploadedImages.Count > 0)
        {
            input.ImageUrl = CombineMedia(input.ImageUrl, uploadedImages);
            ModelState.Remove("Input.ImageUrl");
        }

        if (input.VideoFile is { Length: > 0 })
        {
            var videoFileName = await SaveVideoAsync(input.VideoFile, cancellationToken);
            if (videoFileName is not null)
            {
                input.VideoUrl = videoFileName;
                ModelState.Remove("Input.VideoUrl");
            }
        }

        if (string.IsNullOrWhiteSpace(input.ImageUrl) && string.IsNullOrWhiteSpace(input.VideoUrl))
        {
            ModelState.AddModelError("Input.ImageUrl", "Please keep at least one current media item or upload a new image/video.");
        }

        if (!ModelState.IsValid)
        {
            var viewModel = await adminService.GetProductEditorAsync(input.Id, cancellationToken);
            return View(new ProductEditorViewModel
            {
                Categories = viewModel.Categories,
                Input = input
            });
        }

        try
        {
            var productId = await adminService.SaveProductAsync(input, cancellationToken);
            TempData["FlashMessage"] = input.Id.HasValue ? "Product updated successfully." : "Product created successfully.";
            TempData["FlashTone"] = "success";
            return RedirectToAction(nameof(Edit), new { id = productId });
        }
        catch (InvalidOperationException exception)
        {
            ModelState.AddModelError(string.Empty, exception.Message);
            var viewModel = await adminService.GetProductEditorAsync(input.Id, cancellationToken);
            return View(new ProductEditorViewModel
            {
                Categories = viewModel.Categories,
                Input = input
            });
        }
    }

    [HttpPost("/admin/products/delete/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        try
        {
            await adminService.DeleteProductAsync(id, cancellationToken);
            TempData["FlashMessage"] = "Product deleted.";
            TempData["FlashTone"] = "warning";
        }
        catch (InvalidOperationException exception)
        {
            TempData["FlashMessage"] = exception.Message;
            TempData["FlashTone"] = "warning";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<string?> SaveImageAsync(IFormFile imageFile, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(imageFile.FileName);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedImageExtensions.Contains(extension))
        {
            return null;
        }

        var imagesPath = Path.Combine(webHostEnvironment.WebRootPath, "images");
        Directory.CreateDirectory(imagesPath);

        var fileName = $"{Path.GetFileNameWithoutExtension(Path.GetRandomFileName())}{extension.ToLowerInvariant()}";
        var filePath = Path.Combine(imagesPath, fileName);

        await using var stream = System.IO.File.Create(filePath);
        await imageFile.CopyToAsync(stream, cancellationToken);

        return fileName;
    }

    private async Task<string?> SaveVideoAsync(IFormFile videoFile, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(videoFile.FileName);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedVideoExtensions.Contains(extension))
        {
            return null;
        }

        var videosPath = Path.Combine(webHostEnvironment.WebRootPath, "videos");
        Directory.CreateDirectory(videosPath);

        var fileName = $"{Path.GetFileNameWithoutExtension(Path.GetRandomFileName())}{extension.ToLowerInvariant()}";
        var filePath = Path.Combine(videosPath, fileName);

        await using var stream = System.IO.File.Create(filePath);
        await videoFile.CopyToAsync(stream, cancellationToken);

        return "/videos/" + fileName;
    }

    private static string CombineMedia(string existingMedia, IEnumerable<string> uploadedMedia)
    {
        var media = existingMedia
            .Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Concat(uploadedMedia.Where(item => !string.IsNullOrWhiteSpace(item)).Select(item => item.Trim()))
            .Distinct(StringComparer.OrdinalIgnoreCase);

        return string.Join('|', media);
    }

    private static string RemoveMedia(string? existingMedia, IEnumerable<string> removedMedia)
    {
        var removed = removedMedia
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Select(item => item.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (removed.Count == 0 || string.IsNullOrWhiteSpace(existingMedia))
        {
            return existingMedia ?? string.Empty;
        }

        var media = existingMedia
            .Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(item => !removed.Contains(item));

        return string.Join('|', media);
    }
}
