using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.Cart;
using MhkSurginova.Web.Models.Domain;
using MhkSurginova.Web.Models.ViewModels;

namespace MhkSurginova.Web.Services;

public sealed class CartService(AppDbContext dbContext, IHttpContextAccessor httpContextAccessor) : ICartService
{
    private const string SessionKey = "MhkSurginova.Cart";

    public async Task AddAsync(int productId, int quantity = 1, CancellationToken cancellationToken = default)
    {
        var product = await dbContext.Products
            .Include(existingProduct => existingProduct.Category)
            .SingleOrDefaultAsync(existingProduct => existingProduct.Id == productId, cancellationToken);

        if (product is null)
        {
            throw new InvalidOperationException("The selected product could not be found.");
        }

        if (product.StockQuantity <= 0)
        {
            throw new InvalidOperationException("This product is currently out of stock.");
        }

        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            AddToSessionCart(product, quantity);
            return;
        }

        var cart = await GetOrCreateDbCartAsync(userId, cancellationToken);
        var item = cart.Items.SingleOrDefault(existingItem => existingItem.ProductId == productId);
        var normalizedQuantity = Math.Clamp(Math.Max(quantity, 1), 1, product.StockQuantity);

        if (item is null)
        {
            cart.Items.Add(new CartItem
            {
                ProductId = productId,
                Quantity = normalizedQuantity,
                UnitPriceSnapshot = product.Price
            });
        }
        else
        {
            item.Quantity = Math.Clamp(item.Quantity + normalizedQuantity, 1, Math.Max(product.StockQuantity, 1));
            item.UnitPriceSnapshot = product.Price;
        }

        cart.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task BuyNowAsync(int productId, int quantity = 1, CancellationToken cancellationToken = default)
    {
        await ClearAsync(cancellationToken);
        await AddAsync(productId, quantity, cancellationToken);
    }

    public async Task UpdateAsync(int productId, int quantity, CancellationToken cancellationToken = default)
    {
        if (quantity <= 0)
        {
            await RemoveAsync(productId, cancellationToken);
            return;
        }

        var product = await dbContext.Products.FindAsync([productId], cancellationToken);
        if (product is null)
        {
            return;
        }

        if (product.StockQuantity <= 0)
        {
            await RemoveAsync(productId, cancellationToken);
            return;
        }

        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            var cart = ReadSessionCart();
            var entry = cart.SingleOrDefault(item => item.ProductId == productId);
            if (entry is null)
            {
                return;
            }

            cart.Remove(entry);
            cart.Add(entry with { Quantity = Math.Clamp(quantity, 1, product.StockQuantity) });
            WriteSessionCart(cart);
            return;
        }

        var dbCart = await GetOrCreateDbCartAsync(userId, cancellationToken);
        var dbItem = dbCart.Items.SingleOrDefault(item => item.ProductId == productId);
        if (dbItem is null)
        {
            return;
        }

        dbItem.Quantity = Math.Clamp(quantity, 1, product.StockQuantity);
        dbItem.UnitPriceSnapshot = product.Price;
        dbCart.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(int productId, CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            var remainingItems = ReadSessionCart()
                .Where(item => item.ProductId != productId)
                .ToList();

            WriteSessionCart(remainingItems);
            return;
        }

        var cart = await GetOrCreateDbCartAsync(userId, cancellationToken);
        var item = cart.Items.SingleOrDefault(existingItem => existingItem.ProductId == productId);
        if (item is null)
        {
            return;
        }

        cart.Items.Remove(item);
        cart.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            WriteSessionCart(new List<CartItemSnapshot>());
            return;
        }

        var cart = await GetOrCreateDbCartAsync(userId, cancellationToken);
        cart.Items.Clear();
        cart.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> GetCountAsync(CancellationToken cancellationToken = default) =>
        (await GetLinesAsync(cancellationToken)).Sum(line => line.Quantity);

    public async Task<IReadOnlyList<CartLineViewModel>> GetLinesAsync(CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrWhiteSpace(userId))
        {
            return await GetSessionLinesAsync(cancellationToken);
        }

        var cart = await GetOrCreateDbCartAsync(userId, cancellationToken);
        return cart.Items
            .OrderBy(item => item.Product.Category.Name)
            .ThenBy(item => item.Product.Name)
            .Select(item => new CartLineViewModel
            {
                ProductId = item.ProductId,
                Name = item.Product.Name,
                Sku = item.Product.Sku,
                CategoryName = item.Product.Category.Name,
                CategoryRouteKey = item.Product.Category.RouteKey,
                ImageUrl = item.Product.ImageUrl,
                Quantity = item.Quantity,
                UnitPrice = item.Product.Price,
                StockQuantity = item.Product.StockQuantity,
                Badge = item.Product.Badge
            })
            .ToArray();
    }

    public async Task<OrderSummaryViewModel> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var lines = await GetLinesAsync(cancellationToken);
        return BuildSummary(lines);
    }

    public async Task<CartPageViewModel> GetCartPageAsync(CancellationToken cancellationToken = default)
    {
        var lines = await GetLinesAsync(cancellationToken);

        return new CartPageViewModel
        {
            Items = lines,
            Summary = BuildSummary(lines),
            RecommendedLinks = new[]
            {
                new RelatedPageCardViewModel("Continue Shopping", "Return to the searchable product catalog.", "/Products", "inventory_2"),
                new RelatedPageCardViewModel("Categories", "Jump into specialty-based browsing.", "/Categories", "category"),
                new RelatedPageCardViewModel("Checkout", "Proceed into the secure checkout flow.", "/Checkout", "payments")
            }
        };
    }

    private async Task<IReadOnlyList<CartLineViewModel>> GetSessionLinesAsync(CancellationToken cancellationToken)
    {
        var cart = ReadSessionCart();
        if (cart.Count == 0)
        {
            return Array.Empty<CartLineViewModel>();
        }

        var productIds = cart.Select(item => item.ProductId).Distinct().ToArray();
        var products = await dbContext.Products
            .Include(product => product.Category)
            .Where(product => productIds.Contains(product.Id))
            .ToDictionaryAsync(product => product.Id, cancellationToken);

        var normalizedCart = new List<CartItemSnapshot>();
        var lines = new List<CartLineViewModel>();

        foreach (var entry in cart)
        {
            if (!products.TryGetValue(entry.ProductId, out var product))
            {
                continue;
            }

            if (product.StockQuantity <= 0)
            {
                continue;
            }

            var normalizedQuantity = Math.Clamp(entry.Quantity, 1, product.StockQuantity);
            normalizedCart.Add(entry with { Quantity = normalizedQuantity });

            lines.Add(new CartLineViewModel
            {
                ProductId = product.Id,
                Name = product.Name,
                Sku = product.Sku,
                CategoryName = product.Category.Name,
                CategoryRouteKey = product.Category.RouteKey,
                ImageUrl = product.ImageUrl,
                Quantity = normalizedQuantity,
                UnitPrice = product.Price,
                StockQuantity = product.StockQuantity,
                Badge = product.Badge
            });
        }

        WriteSessionCart(normalizedCart);
        return lines.OrderBy(line => line.CategoryName).ThenBy(line => line.Name).ToArray();
    }

    private async Task<Cart> GetOrCreateDbCartAsync(string userId, CancellationToken cancellationToken)
    {
        var cart = await dbContext.Carts
            .Include(existingCart => existingCart.Items)
                .ThenInclude(item => item.Product)
                    .ThenInclude(product => product.Category)
            .SingleOrDefaultAsync(existingCart => existingCart.UserId == userId, cancellationToken);

        if (cart is null)
        {
            cart = new Cart
            {
                UserId = userId
            };
            dbContext.Carts.Add(cart);
            await dbContext.SaveChangesAsync(cancellationToken);
            cart = await dbContext.Carts
                .Include(existingCart => existingCart.Items)
                    .ThenInclude(item => item.Product)
                        .ThenInclude(product => product.Category)
                .SingleAsync(existingCart => existingCart.UserId == userId, cancellationToken);
        }

        await PromoteSessionCartAsync(cart, cancellationToken);
        return cart;
    }

    private async Task PromoteSessionCartAsync(Cart cart, CancellationToken cancellationToken)
    {
        var sessionItems = ReadSessionCart();
        if (sessionItems.Count == 0)
        {
            return;
        }

        var productIds = sessionItems.Select(item => item.ProductId).Distinct().ToArray();
        var products = await dbContext.Products
            .Where(product => productIds.Contains(product.Id))
            .ToDictionaryAsync(product => product.Id, cancellationToken);

        foreach (var sessionItem in sessionItems)
        {
            if (!products.TryGetValue(sessionItem.ProductId, out var product))
            {
                continue;
            }

            if (product.StockQuantity <= 0)
            {
                continue;
            }

            var existing = cart.Items.SingleOrDefault(item => item.ProductId == sessionItem.ProductId);
            var normalizedQuantity = Math.Clamp(sessionItem.Quantity, 1, product.StockQuantity);

            if (existing is null)
            {
                cart.Items.Add(new CartItem
                {
                    ProductId = sessionItem.ProductId,
                    Quantity = normalizedQuantity,
                    UnitPriceSnapshot = product.Price
                });
            }
            else
            {
                existing.Quantity = Math.Clamp(existing.Quantity + normalizedQuantity, 1, Math.Max(product.StockQuantity, 1));
                existing.UnitPriceSnapshot = product.Price;
            }
        }

        WriteSessionCart(new List<CartItemSnapshot>());
        cart.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private void AddToSessionCart(Product product, int quantity)
    {
        var cart = ReadSessionCart();
        var existing = cart.SingleOrDefault(item => item.ProductId == product.Id);
        var normalizedQuantity = Math.Clamp(Math.Max(quantity, 1), 1, product.StockQuantity);

        if (existing is null)
        {
            cart.Add(new CartItemSnapshot(product.Id, normalizedQuantity));
        }
        else
        {
            cart.Remove(existing);
            cart.Add(existing with
            {
                Quantity = Math.Clamp(existing.Quantity + normalizedQuantity, 1, Math.Max(product.StockQuantity, 1))
            });
        }

        WriteSessionCart(cart);
    }

    private List<CartItemSnapshot> ReadSessionCart()
    {
        var session = httpContextAccessor.HttpContext?.Session;
        if (session is null)
        {
            return [];
        }

        var payload = session.GetString(SessionKey);
        return string.IsNullOrWhiteSpace(payload)
            ? []
            : JsonSerializer.Deserialize<List<CartItemSnapshot>>(payload) ?? [];
    }

    private void WriteSessionCart(List<CartItemSnapshot> items)
    {
        var session = httpContextAccessor.HttpContext?.Session;
        if (session is null)
        {
            return;
        }

        session.SetString(SessionKey, JsonSerializer.Serialize(items));
    }

    private string? GetCurrentUserId() =>
        httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

    private static OrderSummaryViewModel BuildSummary(IReadOnlyCollection<CartLineViewModel> lines)
    {
        var subtotal = lines.Sum(line => line.LineTotal);
        if (subtotal == 0)
        {
            return new OrderSummaryViewModel();
        }

        var shipping = subtotal >= 3000m ? 75m : 145m;
        var tax = Math.Round(subtotal * 0.04m, 2, MidpointRounding.AwayFromZero);
        var discount = subtotal >= 2000m
            ? Math.Round(subtotal * 0.03m, 2, MidpointRounding.AwayFromZero)
            : 0m;

        return new OrderSummaryViewModel
        {
            Subtotal = subtotal,
            Shipping = shipping,
            Tax = tax,
            Discount = discount
        };
    }
}
