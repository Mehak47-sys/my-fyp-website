using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.Domain;
using MhkSurginova.Web.Models.ViewModels;

namespace MhkSurginova.Web.Services;

public sealed class CatalogService(AppDbContext dbContext) : ICatalogService
{
    private const int DefaultPageSize = 9;

    public async Task<HomeIndexViewModel> GetHomeAsync(CancellationToken cancellationToken = default)
    {
        var categories = await dbContext.Categories
            .Include(category => category.Products)
            .OrderBy(category => category.DisplayOrder)
            .ToListAsync(cancellationToken);

        var allFeaturedProducts = await dbContext.Products
            .Include(product => product.Category)
            .Where(product => product.Featured)
            .Where(product => !AdminProductDisplayFilter.HiddenProductSkus.Contains(product.Sku))
            .OrderBy(product => product.Category.DisplayOrder)
            .ThenBy(product => product.Id)
            .ThenBy(product => product.Name)
            .ToListAsync(cancellationToken);

        var categoryLeadProducts = categories
            .Select(category => allFeaturedProducts.FirstOrDefault(product => product.CategoryId == category.Id))
            .Where(product => product is not null)
            .Select(product => product!)
            .ToList();
        var categoryLeadProductIds = categoryLeadProducts.Select(product => product.Id).ToHashSet();
        var featuredProducts = categoryLeadProducts
            .Concat(allFeaturedProducts.Where(product => !categoryLeadProductIds.Contains(product.Id)))
            .ToList();
        var featuredProductIds = featuredProducts.Select(product => product.Id).ToHashSet();

        var heroAppIcons = await dbContext.HeroAppIcons
            .Where(icon => icon.IsActive)
            .OrderBy(icon => icon.DisplayOrder)
            .ThenBy(icon => icon.Name)
            .Select(icon => new HeroAppIconViewModel(
                icon.Name,
                icon.PlatformKey,
                icon.IconUrl,
                icon.LinkUrl,
                icon.AccentColor))
            .ToListAsync(cancellationToken);

        if (featuredProducts.Count < 5)
        {
            var replacementProducts = await dbContext.Products
                .Include(product => product.Category)
                .Where(product => !AdminProductDisplayFilter.HiddenProductSkus.Contains(product.Sku))
                .Where(product => !featuredProductIds.Contains(product.Id))
                .OrderBy(product => product.Category.DisplayOrder)
                .ThenBy(product => product.Id)
                .ThenBy(product => product.Name)
                .Take(5 - featuredProducts.Count)
                .ToListAsync(cancellationToken);

            featuredProducts.AddRange(replacementProducts);
        }

        featuredProducts = featuredProducts.Take(5).ToList();

        return new HomeIndexViewModel
        {
            Categories = categories.Select(MapCategory).ToArray(),
            FeaturedProducts = featuredProducts.Select(MapProduct).ToArray(),
            HeroAppIcons = heroAppIcons,
            Metrics = new[]
            {
                new MetricCardViewModel("Live Categories", categories.Count.ToString(), "Refactored from exported specialty pages into a single connected category system.", "primary"),
                new MetricCardViewModel("Active Products", (await dbContext.Products.CountAsync(cancellationToken)).ToString(), "Dynamic catalog items power category pages, product details, cart, and admin CRUD.", "calm"),
                new MetricCardViewModel("Approved Reviews", (await dbContext.Reviews.CountAsync(review => review.Status == "Approved", cancellationToken)).ToString(), "Customer feedback is moderated and displayed on product pages.", "accent"),
                new MetricCardViewModel("Tracked Orders", (await dbContext.Orders.CountAsync(cancellationToken)).ToString(), "Orders flow into customer dashboards and admin order management.", "warning")
            },
            OperationsLinks = new[]
            {
                new RelatedPageCardViewModel("Browse Products", "Search and filter the surgical catalog.", "/Products", "inventory_2"),
                new RelatedPageCardViewModel("Categories", "Open all surgical specialties from one place.", "/Categories", "category"),
                new RelatedPageCardViewModel("Support", "Get help with procurement or order inquiries.", "/Home/Support", "support_agent")
            },
            CommerceFlow = new[]
            {
                new FlowStepViewModel("01", "Discover", "Browse categories or search the main product catalog."),
                new FlowStepViewModel("02", "Evaluate", "Open dynamic product details, specs, images, and reviews."),
                new FlowStepViewModel("03", "Purchase", "Add to cart or use Buy Now to move into checkout."),
                new FlowStepViewModel("04", "Track", "Monitor order progress from confirmation, dashboard, and tracking pages.")
            }
        };
    }

    public async Task<CategoriesIndexViewModel> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        var categories = await dbContext.Categories
            .Include(category => category.Products)
            .OrderBy(category => category.DisplayOrder)
            .ToListAsync(cancellationToken);

        var featuredProducts = await dbContext.Products
            .Include(product => product.Category)
            .Where(product => product.Featured)
            .Where(product => !AdminProductDisplayFilter.HiddenProductSkus.Contains(product.Sku))
            .OrderBy(product => product.Name)
            .Take(4)
            .ToListAsync(cancellationToken);

        return new CategoriesIndexViewModel
        {
            Categories = categories.Select(MapCategory).ToArray(),
            FeaturedProducts = featuredProducts.Select(MapProduct).ToArray()
        };
    }

    public async Task<CategoryPageViewModel?> GetCategoryAsync(string routeKey, CancellationToken cancellationToken = default)
    {
        var category = await dbContext.Categories
            .Include(existingCategory => existingCategory.Products)
            .SingleOrDefaultAsync(existingCategory => existingCategory.RouteKey == routeKey, cancellationToken);

        if (category is null)
        {
            return null;
        }

        var siblingCategories = await dbContext.Categories
            .Include(existingCategory => existingCategory.Products)
            .OrderBy(existingCategory => existingCategory.DisplayOrder)
            .ToListAsync(cancellationToken);

        return new CategoryPageViewModel
        {
            Category = MapCategory(category),
            SiblingCategories = siblingCategories.Select(MapCategory).ToArray(),
            Products = category.Products
                .Where(IsVisibleProduct)
                .OrderByDescending(product => product.Featured)
                .ThenBy(product => product.Name)
                .Select(MapProduct)
                .ToArray(),
            Highlights = new[]
            {
                new MetricCardViewModel("Products", category.Products.Count(IsVisibleProduct).ToString(), "All products inside this specialty now flow through one clean MVC category page.", "primary"),
                new MetricCardViewModel("Available", category.Products.Count(product => IsVisibleProduct(product) && product.StockQuantity > 0).ToString(), "Live stock data is shared with the public catalog and admin inventory.", "success"),
                new MetricCardViewModel("Low Stock", category.Products.Count(product => IsVisibleProduct(product) && product.StockQuantity < 10).ToString(), "Low-stock items surface in admin inventory and analytics automatically.", "warning")
            },
            RelatedPages = new[]
            {
                new RelatedPageCardViewModel("All Products", "Return to the full product listing with search and sorting.", "/Products", "inventory_2"),
                new RelatedPageCardViewModel("Cart", "Review selected products and continue to checkout.", "/Cart", "shopping_cart"),
                new RelatedPageCardViewModel("Support", "Ask about product suitability or institutional procurement.", "/Home/Support", "support_agent")
            }
        };
    }

    public async Task<ProductCatalogViewModel> GetCatalogAsync(ProductCatalogQueryViewModel query, CancellationToken cancellationToken = default)
    {
        var normalizedQuery = query.Query?.Trim();
        var productsQuery = dbContext.Products
            .Include(product => product.Category)
            .Where(product => !AdminProductDisplayFilter.HiddenProductSkus.Contains(product.Sku))
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            productsQuery = productsQuery.Where(product => product.Category.RouteKey == query.Category);
        }

        if (!string.IsNullOrWhiteSpace(normalizedQuery))
        {
            productsQuery = productsQuery.Where(product =>
                product.Name.Contains(normalizedQuery) ||
                product.Sku.Contains(normalizedQuery) ||
                product.ShortDescription.Contains(normalizedQuery));
        }

        productsQuery = query.Sort switch
        {
            "price-asc" => productsQuery.OrderBy(product => product.Price).ThenBy(product => product.Name),
            "price-desc" => productsQuery.OrderByDescending(product => product.Price).ThenBy(product => product.Name),
            "name" => productsQuery.OrderBy(product => product.Name),
            "stock" => productsQuery.OrderByDescending(product => product.StockQuantity).ThenBy(product => product.Name),
            _ => productsQuery.OrderByDescending(product => product.Featured).ThenBy(product => product.Category.DisplayOrder).ThenBy(product => product.Name)
        };

        var totalResults = await productsQuery.CountAsync(cancellationToken);
        var currentPage = Math.Max(query.Page, 1);
        var totalPages = Math.Max((int)Math.Ceiling(totalResults / (double)DefaultPageSize), 1);
        currentPage = Math.Min(currentPage, totalPages);

        var products = await productsQuery
            .Skip((currentPage - 1) * DefaultPageSize)
            .Take(DefaultPageSize)
            .ToListAsync(cancellationToken);

        var categories = await dbContext.Categories
            .Include(category => category.Products)
            .OrderBy(category => category.DisplayOrder)
            .ToListAsync(cancellationToken);

        return new ProductCatalogViewModel
        {
            Query = new ProductCatalogQueryViewModel
            {
                Query = normalizedQuery,
                Category = query.Category,
                Sort = string.IsNullOrWhiteSpace(query.Sort) ? "featured" : query.Sort,
                Page = currentPage
            },
            Categories = categories.Select(MapCategory).ToArray(),
            Products = products.Select(MapProduct).ToArray(),
            TotalResults = totalResults,
            PageSize = DefaultPageSize,
            TotalPages = totalPages
        };
    }

    public async Task<ProductDetailsViewModel?> GetProductDetailsAsync(string slug, ClaimsPrincipal user, CancellationToken cancellationToken = default)
    {
        var product = await dbContext.Products
            .Include(existingProduct => existingProduct.Category)
            .Include(existingProduct => existingProduct.Images)
            .Include(existingProduct => existingProduct.Reviews)
            .SingleOrDefaultAsync(
                existingProduct => existingProduct.Slug == slug &&
                    !AdminProductDisplayFilter.HiddenProductSkus.Contains(existingProduct.Sku),
                cancellationToken);

        return product is null ? null : await BuildProductDetailsAsync(product, user, cancellationToken);
    }

    public async Task<ProductDetailsViewModel?> GetProductDetailsByIdAsync(int id, ClaimsPrincipal user, CancellationToken cancellationToken = default)
    {
        var product = await dbContext.Products
            .Include(existingProduct => existingProduct.Category)
            .Include(existingProduct => existingProduct.Images)
            .Include(existingProduct => existingProduct.Reviews)
            .SingleOrDefaultAsync(
                existingProduct => existingProduct.Id == id &&
                    !AdminProductDisplayFilter.HiddenProductSkus.Contains(existingProduct.Sku),
                cancellationToken);

        return product is null ? null : await BuildProductDetailsAsync(product, user, cancellationToken);
    }

    private async Task<ProductDetailsViewModel> BuildProductDetailsAsync(Product product, ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        if (product is null)
        {
            throw new ArgumentNullException(nameof(product));
        }

        var relatedProducts = await dbContext.Products
            .Include(existingProduct => existingProduct.Category)
            .Where(existingProduct => existingProduct.CategoryId == product.CategoryId && existingProduct.Id != product.Id)
            .Where(existingProduct => !AdminProductDisplayFilter.HiddenProductSkus.Contains(existingProduct.Sku))
            .OrderByDescending(existingProduct => existingProduct.Featured)
            .ThenBy(existingProduct => existingProduct.Name)
            .Take(4)
            .ToListAsync(cancellationToken);

        var reviews = product.Reviews
            .Where(review => review.Status == "Approved")
            .OrderByDescending(review => review.CreatedAtUtc)
            .Select(review => new ProductReviewViewModel(
                review.Id,
                review.CustomerName,
                review.Rating,
                review.Title,
                review.Comment,
                review.CreatedAtUtc))
            .ToArray();

        return new ProductDetailsViewModel
        {
            Product = MapProduct(product),
            Category = MapCategory(product.Category),
            LongDescription = product.LongDescription,
            Packaging = product.Packaging,
            LeadTimeDays = product.LeadTimeDays,
            Highlights = product.Highlights.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            Specifications = new[]
            {
                new SpecItemViewModel("SKU", product.Sku),
                new SpecItemViewModel("Category", product.Category.Name),
                new SpecItemViewModel("Material", product.Material),
                new SpecItemViewModel("Sterilization", product.SterilizationMethod),
                new SpecItemViewModel("Compliance", product.ComplianceNotes),
                new SpecItemViewModel("Packaging", product.Packaging),
                new SpecItemViewModel("Stock", product.StockQuantity > 0 ? $"{product.StockQuantity} units available" : "Out of stock")
            },
            RelatedProducts = relatedProducts.Select(MapProduct).ToArray(),
            RelatedPages = new[]
            {
                new RelatedPageCardViewModel("Category Page", "Browse more products in the same specialty.", $"/Categories/{product.Category.RouteKey}", "category"),
                new RelatedPageCardViewModel("Products Catalog", "Return to the main searchable catalog.", "/Products", "inventory_2"),
                new RelatedPageCardViewModel("Support", "Need help or an institutional quote? Contact the support desk.", "/Home/Support", "support_agent")
            },
            Gallery = product.Images
                .OrderBy(image => image.DisplayOrder)
                .Select(image => new ProductGalleryImageViewModel(image.ImageUrl, image.AltText, image.IsPrimary))
                .ToArray(),
            Reviews = reviews,
            ReviewForm = new ReviewInputModel { ProductId = product.Id },
            CanSubmitReview = user.Identity?.IsAuthenticated == true && !user.IsInRole("Admin")
        };
    }

    private static CategorySummaryViewModel MapCategory(Category category) =>
        new(
            category.Id,
            category.RouteKey,
            category.Name,
            category.Headline,
            category.Summary,
            category.ImageUrl,
            category.AccentIcon,
            category.Products.Count(IsVisibleProduct));

    private static bool IsVisibleProduct(Product product) =>
        !AdminProductDisplayFilter.HiddenProductSkus.Contains(product.Sku);

    private static ProductSummaryViewModel MapProduct(Product product) =>
        new(
            product.Id,
            product.Slug,
            product.Category.RouteKey,
            product.Category.Name,
            product.Name,
            product.Sku,
            product.ShortDescription,
            product.ImageUrl,
            product.Badge,
            product.Price,
            product.CompareAtPrice,
            product.VideoUrl,
            product.ExternalLink,
            product.StockQuantity,
            product.Material,
            product.ComplianceNotes);
}
