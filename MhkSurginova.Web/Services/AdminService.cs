using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using System.IO;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.Domain;
using MhkSurginova.Web.Models.ViewModels;

namespace MhkSurginova.Web.Services;

public sealed class AdminService(
    AppDbContext dbContext,
    INotificationService notificationService,
    IEmailService emailService,
    IWebHostEnvironment webHostEnvironment) : IAdminService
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

    public async Task<AdminDashboardViewModel> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var categoryBreakdown = await BuildCategoryBreakdownAsync(cancellationToken);
        var recentOrders = await BuildOrderRowsAsync(cancellationToken);
        var inventoryRows = await BuildInventoryRowsAsync(cancellationToken);
        var adminNotifications = await dbContext.Notifications
            .Where(notification => notification.Audience == IdentitySeedData.AdminRole && !notification.IsRead)
            .CountAsync(cancellationToken);

        return new AdminDashboardViewModel
        {
            Metrics = new[]
            {
                new AdminMetricCardViewModel("inventory_2", "Products", (await dbContext.Products.CountAsync(cancellationToken)).ToString(), "Live catalog records shared with the storefront.", "primary"),
                new AdminMetricCardViewModel("category", "Categories", (await dbContext.Categories.CountAsync(cancellationToken)).ToString(), "All discovered exports are consolidated into dynamic public categories.", "calm"),
                new AdminMetricCardViewModel("shopping_cart", "Orders", (await dbContext.Orders.CountAsync(cancellationToken)).ToString(), "Checkout writes directly into admin order management.", "accent"),
                new AdminMetricCardViewModel("notifications", "Unread Alerts", adminNotifications.ToString(), "New orders and reviews create actionable admin notifications.", "warning")
            },
            CategoryBreakdown = categoryBreakdown,
            RecentOrders = recentOrders.Take(5).ToArray(),
            LowStockProducts = inventoryRows.Where(row => row.NeedsAttention).Take(5).ToArray()
        };
    }

    public async Task<AdminProductsViewModel> GetProductsAsync(CancellationToken cancellationToken = default) =>
        new()
        {
            Products = await dbContext.Products
                .Include(product => product.Category)
                .Where(product => !AdminProductDisplayFilter.HiddenProductSkus.Contains(product.Sku))
                .OrderBy(product => product.Category.DisplayOrder)
                .ThenBy(product => product.Name)
                .Select(product => new AdminProductRowViewModel(
                    product.Id,
                    product.ImageUrl,
                    product.Name,
                    product.Category.Name,
                    product.Category.RouteKey,
                    product.Sku,
                    product.Price,
                    product.StockQuantity,
                    product.Featured,
                    product.Badge,
                    product.StockQuantity < 10 ? "Low Stock" : "Active"))
                .ToArrayAsync(cancellationToken)
        };

    public async Task<ProductEditorViewModel> GetProductEditorAsync(int? id, CancellationToken cancellationToken = default)
    {
        var categories = await GetCategoryChoicesAsync(cancellationToken);
        if (!id.HasValue)
        {
            var defaultCategory = categories.FirstOrDefault();
            return new ProductEditorViewModel
            {
                Categories = categories,
                Input = new AdminProductInputModel
                {
                    CategoryId = defaultCategory?.Id ?? 0,
                    Badge = "New Arrival",
                    ImageUrl = defaultCategory is null
                        ? string.Empty
                        : (await dbContext.Categories.Where(category => category.Id == defaultCategory.Id).Select(category => category.ImageUrl).SingleAsync(cancellationToken))
                }
            };
        }

        var product = await dbContext.Products
            .Include(existingProduct => existingProduct.Images)
            .SingleAsync(existingProduct => existingProduct.Id == id.Value, cancellationToken);

        return new ProductEditorViewModel
        {
            Categories = categories,
            Input = new AdminProductInputModel
            {
                Id = product.Id,
                CategoryId = product.CategoryId,
                Name = product.Name,
                Slug = product.Slug,
                Sku = product.Sku,
                Badge = product.Badge,
                ShortDescription = product.ShortDescription,
                LongDescription = product.LongDescription,
                Price = product.Price,
                CompareAtPrice = product.CompareAtPrice,
                StockQuantity = product.StockQuantity,
                Material = product.Material,
                SterilizationMethod = product.SterilizationMethod,
                ComplianceNotes = product.ComplianceNotes,
                ClinicalApplication = product.ClinicalApplication,
                Highlights = product.Highlights,
                Packaging = product.Packaging,
                LeadTimeDays = product.LeadTimeDays,
                Featured = product.Featured,
                ImageUrl = product.ImageUrl,
                VideoUrl = product.VideoUrl,
                ExternalLink = product.ExternalLink
            }
        };
    }

    public async Task<int> SaveProductAsync(AdminProductInputModel input, CancellationToken cancellationToken = default)
    {
        var normalizedSlug = NormalizeSlug(input.Slug, input.Name);
        var normalizedSku = input.Sku.Trim().ToUpperInvariant();
        input.Slug = normalizedSlug;
        input.Sku = normalizedSku;

        var duplicateSku = await dbContext.Products
            .AnyAsync(product => product.Sku == normalizedSku && product.Id != input.Id, cancellationToken);
        if (duplicateSku)
        {
            throw new InvalidOperationException("A product with this SKU already exists.");
        }

        var duplicateSlug = await dbContext.Products
            .AnyAsync(product => product.Slug == normalizedSlug && product.Id != input.Id, cancellationToken);
        if (duplicateSlug)
        {
            throw new InvalidOperationException("A product with this slug already exists.");
        }

        Product product;
        if (input.Id.HasValue)
        {
            product = await dbContext.Products
                .Include(existingProduct => existingProduct.Images)
                .SingleAsync(existingProduct => existingProduct.Id == input.Id.Value, cancellationToken);
        }
        else
        {
            product = new Product();
            dbContext.Products.Add(product);
        }

        product.CategoryId = input.CategoryId;
        product.Name = input.Name.Trim();
        product.Slug = normalizedSlug;
        product.Sku = normalizedSku;
        product.Badge = input.Badge.Trim();
        product.ShortDescription = input.ShortDescription.Trim();
        product.LongDescription = input.LongDescription.Trim();
        product.Price = input.Price;
        product.CompareAtPrice = input.CompareAtPrice;
        product.StockQuantity = input.StockQuantity;
        product.Material = input.Material.Trim();
        product.SterilizationMethod = input.SterilizationMethod.Trim();
        product.ComplianceNotes = input.ComplianceNotes.Trim();
        product.ClinicalApplication = input.ClinicalApplication.Trim();
        product.Highlights = input.Highlights.Trim();
        product.Packaging = input.Packaging.Trim();
        product.LeadTimeDays = input.LeadTimeDays;
        product.Featured = input.Featured;
        var imageUrlMediaItems = ParseMedia(input.ImageUrl)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var imageItems = imageUrlMediaItems.Where(media => !IsVideoPath(media)).ToArray();
        var videoItems = imageUrlMediaItems
            .Where(IsVideoPath)
            .Concat(ParseMedia(input.VideoUrl))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        product.ImageUrl = string.Join('|', imageItems);
        if (!input.Id.HasValue || !string.IsNullOrWhiteSpace(input.VideoUrl) || videoItems.Length > 0 || input.RemovedMediaUrls.Count > 0)
        {
            product.VideoUrl = TrimToNull(videoItems.LastOrDefault());
        }

        product.ExternalLink = TrimToNull(input.ExternalLink);
        product.Brand = "MHK Surginova";

        await dbContext.SaveChangesAsync(cancellationToken);

        await dbContext.Entry(product).Collection(existingProduct => existingProduct.Images).LoadAsync(cancellationToken);
        var activeImageUrls = imageItems.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var image in product.Images.ToArray())
        {
            if (!activeImageUrls.Contains(image.ImageUrl))
            {
                dbContext.ProductImages.Remove(image);
            }
            else
            {
                image.AltText = product.Name;
                image.IsPrimary = false;
            }
        }

        var displayOrder = 1;
        foreach (var imagePath in imageItems)
        {
            var productImage = product.Images
                .FirstOrDefault(image => string.Equals(image.ImageUrl, imagePath, StringComparison.OrdinalIgnoreCase));

            if (productImage is null)
            {
                product.Images.Add(new ProductImage
                {
                    ProductId = product.Id,
                    ImageUrl = imagePath,
                    AltText = product.Name,
                    DisplayOrder = displayOrder,
                    IsPrimary = displayOrder == 1
                });
            }
            else
            {
                productImage.DisplayOrder = displayOrder;
                productImage.IsPrimary = displayOrder == 1;
            }

            displayOrder++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return product.Id;
    }

    private static string NormalizeSlug(string slug, string fallbackName)
    {
        var source = string.IsNullOrWhiteSpace(slug) ? fallbackName : slug;
        var normalized = new string(source
            .Trim()
            .ToLowerInvariant()
            .Select(character => char.IsLetterOrDigit(character) ? character : '-')
            .ToArray());

        while (normalized.Contains("--", StringComparison.Ordinal))
        {
            normalized = normalized.Replace("--", "-", StringComparison.Ordinal);
        }

        return normalized.Trim('-');
    }

    public async Task DeleteProductAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await dbContext.Products.FindAsync([id], cancellationToken);
        if (product is null)
        {
            return;
        }

        var hasHistoricalOrders = await dbContext.OrderItems.AnyAsync(item => item.ProductId == id, cancellationToken);
        if (hasHistoricalOrders)
        {
            throw new InvalidOperationException("This product is already referenced by saved orders and cannot be deleted. Update it instead of removing it.");
        }

        dbContext.Products.Remove(product);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<CategoriesViewModel> GetCategoriesAsync(int? editId = null, CancellationToken cancellationToken = default)
    {
        var categories = await dbContext.Categories
            .Include(category => category.Products)
            .OrderBy(category => category.DisplayOrder)
            .ToListAsync(cancellationToken);

        var selected = editId.HasValue
            ? categories.SingleOrDefault(category => category.Id == editId.Value)
            : null;

        return new CategoriesViewModel
        {
            Categories = categories
                .Select(category => new AdminCategoryRowViewModel(
                    category.Id,
                    category.ImageUrl,
                    category.RouteKey,
                    category.Name,
                    category.Headline,
                    category.Products.Count,
                    category.Featured,
                    category.DisplayOrder))
                .ToArray(),
            Editor = selected is null
                ? new AdminCategoryInputModel
                {
                    RouteKey = "NewCategory",
                    Name = "New Category",
                    Headline = "New Clinical Category",
                    Summary = "Create a new category and attach products through the shared storefront flow.",
                    HeroDescription = "Use this editor to add or update a clinical category connected to storefront and admin navigation.",
                    ImageUrl = categories.FirstOrDefault()?.ImageUrl ?? string.Empty,
                    AccentIcon = "category",
                    DisplayOrder = categories.Count + 1,
                    Featured = true
                }
                : new AdminCategoryInputModel
                {
                    Id = selected.Id,
                    RouteKey = selected.RouteKey,
                    Name = selected.Name,
                    Headline = selected.Headline,
                    Summary = selected.Summary,
                    HeroDescription = selected.HeroDescription,
                    ImageUrl = selected.ImageUrl,
                    AccentIcon = selected.AccentIcon,
                    DisplayOrder = selected.DisplayOrder,
                    Featured = selected.Featured
                }
        };
    }

    public async Task SaveCategoryAsync(AdminCategoryInputModel input, CancellationToken cancellationToken = default)
    {
        var duplicate = await dbContext.Categories
            .AnyAsync(category => category.RouteKey == input.RouteKey && category.Id != input.Id, cancellationToken);
        if (duplicate)
        {
            throw new InvalidOperationException("A category with this route key already exists.");
        }

        Category category;
        if (input.Id.HasValue)
        {
            category = await dbContext.Categories.SingleAsync(existingCategory => existingCategory.Id == input.Id.Value, cancellationToken);
        }
        else
        {
            category = new Category();
            dbContext.Categories.Add(category);
        }

        category.RouteKey = input.RouteKey.Trim();
        category.Name = input.Name.Trim();
        category.Headline = input.Headline.Trim();
        category.Summary = input.Summary.Trim();
        category.HeroDescription = input.HeroDescription.Trim();
        category.AccentIcon = input.AccentIcon.Trim();

        var webRoot = webHostEnvironment.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

        var uploadedMedia = new List<string>();

        foreach (var imageFile in input.ImageFiles.Where(file => file.Length > 0))
        {
            var imagePath = await SaveUploadedMediaAsync(
                imageFile,
                Path.Combine(webRoot, "images", "categories"),
                "/images/categories/",
                AllowedImageExtensions,
                cancellationToken);

            if (imagePath is not null)
            {
                uploadedMedia.Add(imagePath);
            }
        }

        if (input.VideoFile is not null && input.VideoFile.Length > 0)
        {
            var videoPath = await SaveUploadedMediaAsync(
                input.VideoFile,
                Path.Combine(webRoot, "videos", "categories"),
                "/videos/categories/",
                AllowedVideoExtensions,
                cancellationToken);

            if (videoPath is not null)
            {
                uploadedMedia.Add(videoPath);
            }
        }

        var categoryMedia = ParseMedia(input.ImageUrl)
            .Concat(ParseMedia(input.VideoUrl))
            .Concat(uploadedMedia)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        category.ImageUrl = string.Join('|', categoryMedia.Where(media => !IsVideoPath(media)).Concat(categoryMedia.Where(IsVideoPath)));
        category.DisplayOrder = input.DisplayOrder;
        category.Featured = input.Featured;

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteCategoryAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await dbContext.Categories
            .Include(existingCategory => existingCategory.Products)
            .SingleOrDefaultAsync(existingCategory => existingCategory.Id == id, cancellationToken);

        if (category is null)
        {
            return;
        }

        if (category.Products.Count > 0)
        {
            throw new InvalidOperationException("This category still contains products. Reassign or remove those products before deleting it.");
        }

        dbContext.Categories.Remove(category);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<OrdersViewModel> GetOrdersAsync(CancellationToken cancellationToken = default)
    {
        var rows = await BuildOrderRowsAsync(cancellationToken);

        return new OrdersViewModel
        {
            Metrics = new[]
            {
                new AdminMetricCardViewModel("shopping_cart", "Orders", rows.Count.ToString(), "Connected checkout orders visible in admin.", "primary"),
                new AdminMetricCardViewModel("payments", "Revenue", rows.Sum(row => row.Total).ToString("C0"), "Calculated from persisted order totals.", "accent"),
                new AdminMetricCardViewModel("travel_explore", "Tracked", rows.Count(row => row.Status != "Draft").ToString(), "Order timelines remain available to tracking pages.", "calm")
            },
            Orders = rows
        };
    }

    public async Task<AdminOrderDetailsViewModel?> GetOrderDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await dbContext.Orders
            .Include(existingOrder => existingOrder.Items)
                .ThenInclude(item => item.Product)
                    .ThenInclude(product => product!.Category)
            .Include(existingOrder => existingOrder.TimelineEvents)
            .SingleOrDefaultAsync(existingOrder => existingOrder.Id == id, cancellationToken);

        if (order is null)
        {
            return null;
        }

        return new AdminOrderDetailsViewModel
        {
            Order = new AdminOrderRowViewModel(
                order.Id,
                order.OrderNumber,
                order.TrackingNumber,
                order.CustomerName,
                order.Organization,
                order.TaxId,
                order.Status,
                order.Total,
                order.PlacedAtUtc,
                order.Items.Count),
            Items = order.Items
                .Select(item => new CartLineViewModel
                {
                    ProductId = item.ProductId,
                    Name = item.ProductName,
                    Sku = item.ProductSku,
                    CategoryName = item.Product?.Category.Name ?? "Catalog",
                    CategoryRouteKey = item.Product?.Category.RouteKey ?? string.Empty,
                    ImageUrl = item.Product?.ImageUrl ?? string.Empty,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    StockQuantity = item.Product?.StockQuantity ?? 0,
                    Badge = item.Product?.Badge ?? "Order Item"
                })
                .ToArray(),
            Timeline = order.TimelineEvents
                .OrderBy(eventItem => eventItem.EventUtc)
                .Select(eventItem => new TrackingEventViewModel(
                    eventItem.EventUtc,
                    eventItem.Title,
                    eventItem.Description,
                    eventItem.Status))
                .ToArray(),
            UpdateStatus = new AdminOrderStatusInputModel
            {
                OrderId = order.Id,
                Status = order.Status,
                ShipmentStatus = order.ShipmentStatus,
                TimelineTitle = "Status updated",
                TimelineDescription = "Order status was updated from the admin workspace."
            }
        };
    }

    public async Task UpdateOrderStatusAsync(AdminOrderStatusInputModel input, CancellationToken cancellationToken = default)
    {
        var order = await dbContext.Orders
            .Include(existingOrder => existingOrder.TimelineEvents)
            .SingleOrDefaultAsync(existingOrder => existingOrder.Id == input.OrderId, cancellationToken);

        if (order is null)
        {
            return;
        }

        order.Status = input.Status.Trim();
        order.ShipmentStatus = input.ShipmentStatus.Trim();
        order.TimelineEvents.Add(new OrderTimelineEvent
        {
            Status = order.Status,
            Title = input.TimelineTitle.Trim(),
            Description = input.TimelineDescription.Trim(),
            EventUtc = DateTimeOffset.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(order.CustomerId))
        {
            await notificationService.NotifyUserAsync(
                order.CustomerId,
                "Order",
                $"Order {order.OrderNumber} updated",
                $"{input.TimelineTitle.Trim()} - {input.TimelineDescription.Trim()}",
                $"/Account/Orders/{order.Id}",
                order.Id,
                cancellationToken);
        }

        await emailService.SendAsync(
            order.CustomerEmail,
            $"MHK Surginova order {order.OrderNumber} updated",
            $"""
            <h2>Order Update</h2>
            <p>Your order <strong>{order.OrderNumber}</strong> is now marked as <strong>{order.Status}</strong>.</p>
            <p>{input.TimelineDescription.Trim()}</p>
            <p>Tracking reference: <strong>{order.TrackingNumber}</strong></p>
            """,
            cancellationToken);
    }

    public async Task<ReturnsViewModel> GetReturnsAsync(CancellationToken cancellationToken = default)
    {
        var returns = (await dbContext.ReturnRequests
                .Include(request => request.Order)
                .ToListAsync(cancellationToken))
            .OrderByDescending(request => request.RequestedAtUtc)
            .ToArray();

        return new ReturnsViewModel
        {
            Metrics = new[]
            {
                new AdminMetricCardViewModel("assignment_return", "Open Returns", returns.Count(request => request.Status != "Resolved").ToString(), "Return requests linked to live orders.", "warning"),
                new AdminMetricCardViewModel("sync_problem", "Reviewing", returns.Count(request => request.Status == "Reviewing").ToString(), "Packaging and logistics investigations in progress.", "accent"),
                new AdminMetricCardViewModel("check_circle", "Resolved", returns.Count(request => request.Status == "Resolved").ToString(), "Resolution state feeds the admin workflow.", "calm")
            },
            Returns = returns
                .Select(request => new AdminReturnRowViewModel(
                    request.Id,
                    request.Order.OrderNumber,
                    request.Order.TrackingNumber,
                    request.Status,
                    request.Reason,
                    request.RequestedAtUtc))
                .ToArray()
        };
    }

    public async Task ResolveReturnAsync(int id, CancellationToken cancellationToken = default)
    {
        var request = await dbContext.ReturnRequests.FindAsync([id], cancellationToken);
        if (request is null)
        {
            return;
        }

        request.Status = "Resolved";
        request.ResolutionNotes = "Resolved through admin return workflow.";
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<InventoryViewModel> GetInventoryAsync(CancellationToken cancellationToken = default)
    {
        var rows = await BuildInventoryRowsAsync(cancellationToken);

        return new InventoryViewModel
        {
            Metrics = new[]
            {
                new AdminMetricCardViewModel("inventory", "Tracked Items", rows.Count.ToString(), "Inventory is derived from the same product records used publicly.", "primary"),
                new AdminMetricCardViewModel("warning", "Needs Attention", rows.Count(row => row.NeedsAttention).ToString(), "Low-stock or long lead-time items appear here first.", "warning"),
                new AdminMetricCardViewModel("local_shipping", "Avg Lead Time", $"{(rows.Count == 0 ? 0 : (int)Math.Round(rows.Average(row => row.LeadTimeDays)))} days", "Used by checkout and logistics summaries.", "calm")
            },
            Rows = rows
        };
    }

    public async Task<AdminAnalyticsViewModel> GetAnalyticsAsync(CancellationToken cancellationToken = default)
    {
        var categoryBreakdown = await BuildCategoryBreakdownAsync(cancellationToken);
        var topOrders = await BuildOrderRowsAsync(cancellationToken);

        return new AdminAnalyticsViewModel
        {
            Metrics = new[]
            {
                new AdminMetricCardViewModel("analytics", "Category Mix", categoryBreakdown.Count.ToString(), "Admin analytics stays separate from the public header while reflecting live data.", "primary"),
                new AdminMetricCardViewModel("payments", "Revenue", topOrders.Sum(order => order.Total).ToString("C0"), "Derived from persisted orders.", "accent"),
                new AdminMetricCardViewModel("inventory_2", "Low Stock", categoryBreakdown.Sum(item => item.LowStockProducts).ToString(), "Inventory pressure stays connected to analytics.", "warning")
            },
            CategoryBreakdown = categoryBreakdown,
            TopOrders = topOrders
        };
    }

    public async Task<ProfileViewModel> GetProfileAsync(CancellationToken cancellationToken = default)
    {
        var profile = await dbContext.AdminProfiles.OrderBy(existingProfile => existingProfile.Id).FirstAsync(cancellationToken);

        return new ProfileViewModel
        {
            Input = new AdminProfileInputModel
            {
                Id = profile.Id,
                FullName = profile.FullName,
                Title = profile.Title,
                Email = profile.Email,
                Phone = profile.Phone,
                Location = profile.Location,
                PreferredRegion = profile.PreferredRegion,
                Bio = profile.Bio
            },
            Metrics = new[]
            {
                new AdminMetricCardViewModel("person", "Role", profile.Title, "Primary operational contact across procurement and analytics.", "primary"),
                new AdminMetricCardViewModel("public", "Region", profile.PreferredRegion, "Used for logistics and supplier communication views.", "calm"),
                new AdminMetricCardViewModel("mail", "Email", profile.Email, "Shared across admin-facing support and system flows.", "accent")
            }
        };
    }

    public async Task SaveProfileAsync(AdminProfileInputModel input, CancellationToken cancellationToken = default)
    {
        var profile = await dbContext.AdminProfiles.SingleAsync(existingProfile => existingProfile.Id == input.Id, cancellationToken);

        profile.FullName = input.FullName.Trim();
        profile.Title = input.Title.Trim();
        profile.Email = input.Email.Trim();
        profile.Phone = input.Phone.Trim();
        profile.Location = input.Location.Trim();
        profile.PreferredRegion = input.PreferredRegion.Trim();
        profile.Bio = input.Bio.Trim();

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<CategoryChoiceViewModel>> GetCategoryChoicesAsync(CancellationToken cancellationToken) =>
        await dbContext.Categories
            .OrderBy(category => category.DisplayOrder)
            .Select(category => new CategoryChoiceViewModel(category.Id, category.Name, category.RouteKey))
            .ToArrayAsync(cancellationToken);

    private static string[] ParseMedia(string? media) =>
        string.IsNullOrWhiteSpace(media)
            ? []
            : media.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static string? TrimToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsVideoPath(string mediaPath)
    {
        var extension = Path.GetExtension(mediaPath.Split('?', '#')[0]);
        return !string.IsNullOrWhiteSpace(extension) && AllowedVideoExtensions.Contains(extension);
    }

    private static async Task<string?> SaveUploadedMediaAsync(
        IFormFile file,
        string targetDirectory,
        string publicPathPrefix,
        ISet<string> allowedExtensions,
        CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(extension) || !allowedExtensions.Contains(extension))
        {
            return null;
        }

        Directory.CreateDirectory(targetDirectory);
        var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var filePath = Path.Combine(targetDirectory, fileName);
        await using var stream = System.IO.File.Create(filePath);
        await file.CopyToAsync(stream, cancellationToken);

        return publicPathPrefix + fileName;
    }

    private async Task<IReadOnlyList<AdminOrderRowViewModel>> BuildOrderRowsAsync(CancellationToken cancellationToken)
    {
        var orders = (await dbContext.Orders
                .Include(order => order.Items)
                .ToListAsync(cancellationToken))
            .OrderByDescending(order => order.PlacedAtUtc)
            .ToArray();

        return orders.Select(order => new AdminOrderRowViewModel(
            order.Id,
            order.OrderNumber,
            order.TrackingNumber,
            order.CustomerName,
            order.Organization,
            order.TaxId,
            order.Status,
            order.Total,
            order.PlacedAtUtc,
            order.Items.Count)).ToArray();
    }

    private async Task<IReadOnlyList<InventoryRowViewModel>> BuildInventoryRowsAsync(CancellationToken cancellationToken)
    {
        var products = await dbContext.Products
            .Include(product => product.Category)
            .Where(product => !AdminProductDisplayFilter.HiddenProductSkus.Contains(product.Sku))
            .OrderBy(product => product.StockQuantity)
            .ThenBy(product => product.Name)
            .ToListAsync(cancellationToken);

        return products.Select(product => new InventoryRowViewModel(
            product.Id,
            product.Name,
            product.Category.Name,
            product.Sku,
            product.StockQuantity,
            product.LeadTimeDays,
            product.Badge,
            product.StockQuantity < 10 || product.LeadTimeDays > 4)).ToArray();
    }

    private async Task<IReadOnlyList<CategoryBreakdownViewModel>> BuildCategoryBreakdownAsync(CancellationToken cancellationToken)
    {
        var categories = await dbContext.Categories
            .Include(category => category.Products)
            .OrderBy(category => category.DisplayOrder)
            .ToListAsync(cancellationToken);

        var productLookup = await dbContext.Products
            .Include(product => product.Category)
            .ToDictionaryAsync(product => product.Id, cancellationToken);

        var orderItems = await dbContext.OrderItems.ToListAsync(cancellationToken);
        var totalRevenue = orderItems.Sum(item => item.UnitPrice * item.Quantity);

        return categories.Select(category =>
        {
            var categoryRevenue = orderItems
                .Where(item => productLookup.TryGetValue(item.ProductId, out var product) && product.CategoryId == category.Id)
                .Sum(item => item.UnitPrice * item.Quantity);

            var revenueShare = totalRevenue == 0m
                ? 0m
                : Math.Round((categoryRevenue / totalRevenue) * 100m, 1, MidpointRounding.AwayFromZero);

            return new CategoryBreakdownViewModel(
                category.Name,
                category.Products.Count,
                revenueShare,
                category.Products.Count(product => product.StockQuantity < 10));
        }).ToArray();
    }
}
