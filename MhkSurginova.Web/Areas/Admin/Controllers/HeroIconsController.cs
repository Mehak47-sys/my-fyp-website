using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.Domain;
using MhkSurginova.Web.Models.ViewModels;

namespace MhkSurginova.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = IdentitySeedData.AdminRole)]
public sealed class HeroIconsController(AppDbContext dbContext, IWebHostEnvironment webHostEnvironment) : Controller
{
    private static readonly HashSet<string> AllowedIconExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".svg",
        ".png",
        ".jpg",
        ".jpeg",
        ".webp"
    };

    [HttpGet("/admin/hero-icons")]
    public async Task<IActionResult> Index(int? editId, CancellationToken cancellationToken) =>
        View(await BuildViewModelAsync(editId, null, cancellationToken));

    [HttpPost("/admin/hero-icons")]
    public async Task<IActionResult> Index(
        [Bind(Prefix = "Editor")] AdminHeroAppIconInputModel input,
        [FromForm(Name = "Editor.IconFile")] IFormFile? iconFile,
        CancellationToken cancellationToken)
    {
        input.IconFile = iconFile;

        if (input.IconFile is { Length: > 0 })
        {
            var iconUrl = await SaveIconAsync(input.IconFile, cancellationToken);
            if (iconUrl is null)
            {
                ModelState.AddModelError("Editor.IconFile", "Please upload a valid SVG, PNG, JPG, or WEBP icon.");
            }
            else
            {
                input.IconUrl = iconUrl;
                ModelState.Remove("Editor.IconUrl");
            }
        }

        if (!ModelState.IsValid)
        {
            return View(await BuildViewModelAsync(input.Id, input, cancellationToken));
        }

        var duplicate = await dbContext.HeroAppIcons
            .AnyAsync(icon => icon.PlatformKey == input.PlatformKey.Trim() && icon.Id != input.Id, cancellationToken);
        if (duplicate)
        {
            ModelState.AddModelError("Editor.PlatformKey", "This platform key is already used.");
            return View(await BuildViewModelAsync(input.Id, input, cancellationToken));
        }

        HeroAppIcon icon;
        if (input.Id.HasValue)
        {
            icon = await dbContext.HeroAppIcons
                .SingleAsync(existingIcon => existingIcon.Id == input.Id.Value, cancellationToken);
        }
        else
        {
            icon = new HeroAppIcon();
            dbContext.HeroAppIcons.Add(icon);
        }

        icon.Name = input.Name.Trim();
        icon.PlatformKey = input.PlatformKey.Trim().ToLowerInvariant();
        icon.IconUrl = input.IconUrl.Trim();
        icon.LinkUrl = input.LinkUrl.Trim();
        icon.AccentColor = input.AccentColor.Trim();
        icon.DisplayOrder = input.DisplayOrder;
        icon.IsActive = input.IsActive;

        await dbContext.SaveChangesAsync(cancellationToken);

        TempData["FlashMessage"] = input.Id.HasValue ? "Hero icon updated." : "Hero icon added.";
        TempData["FlashTone"] = "success";
        return RedirectToAction(nameof(Index), new { editId = icon.Id });
    }

    [HttpPost("/admin/hero-icons/delete/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var icon = await dbContext.HeroAppIcons.SingleOrDefaultAsync(existingIcon => existingIcon.Id == id, cancellationToken);
        if (icon is not null)
        {
            dbContext.HeroAppIcons.Remove(icon);
            await dbContext.SaveChangesAsync(cancellationToken);
            TempData["FlashMessage"] = "Hero icon deleted.";
            TempData["FlashTone"] = "warning";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<HeroAppIconsViewModel> BuildViewModelAsync(
        int? editId,
        AdminHeroAppIconInputModel? editorOverride,
        CancellationToken cancellationToken)
    {
        var icons = await dbContext.HeroAppIcons
            .OrderBy(icon => icon.DisplayOrder)
            .ThenBy(icon => icon.Name)
            .ToListAsync(cancellationToken);

        var selected = editId.HasValue
            ? icons.SingleOrDefault(icon => icon.Id == editId.Value)
            : null;

        return new HeroAppIconsViewModel
        {
            Icons = icons
                .Select(icon => new AdminHeroAppIconRowViewModel(
                    icon.Id,
                    icon.Name,
                    icon.PlatformKey,
                    icon.IconUrl,
                    icon.LinkUrl,
                    icon.AccentColor,
                    icon.DisplayOrder,
                    icon.IsActive))
                .ToArray(),
            Editor = editorOverride ?? (selected is null
                ? new AdminHeroAppIconInputModel
                {
                    Name = "WhatsApp",
                    PlatformKey = "whatsapp",
                    IconUrl = "/images/app-icons/whatsapp.svg",
                    LinkUrl = "https://wa.me/",
                    AccentColor = "#22c55e",
                    DisplayOrder = icons.Count + 1,
                    IsActive = true
                }
                : new AdminHeroAppIconInputModel
                {
                    Id = selected.Id,
                    Name = selected.Name,
                    PlatformKey = selected.PlatformKey,
                    IconUrl = selected.IconUrl,
                    LinkUrl = selected.LinkUrl,
                    AccentColor = selected.AccentColor,
                    DisplayOrder = selected.DisplayOrder,
                    IsActive = selected.IsActive
                })
        };
    }

    private async Task<string?> SaveIconAsync(IFormFile iconFile, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(iconFile.FileName);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedIconExtensions.Contains(extension))
        {
            return null;
        }

        var iconsPath = Path.Combine(webHostEnvironment.WebRootPath, "images", "app-icons");
        Directory.CreateDirectory(iconsPath);

        var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var filePath = Path.Combine(iconsPath, fileName);

        await using var stream = System.IO.File.Create(filePath);
        await iconFile.CopyToAsync(stream, cancellationToken);

        return $"/images/app-icons/{fileName}";
    }
}
