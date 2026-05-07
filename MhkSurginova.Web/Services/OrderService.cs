using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MhkSurginova.Web.Data;
using MhkSurginova.Web.Models.Domain;
using MhkSurginova.Web.Models.Identity;
using MhkSurginova.Web.Models.ViewModels;

namespace MhkSurginova.Web.Services;

public sealed class OrderService(
    AppDbContext dbContext,
    ICartService cartService,
    IPaymentSettingsService paymentSettingsService,
    INotificationService notificationService,
    IEmailService emailService,
    UserManager<ApplicationUser> userManager) : IOrderService
{
    public async Task<CheckoutPageViewModel> GetCheckoutPageAsync(
        ClaimsPrincipal user,
        CheckoutInputModel? input = null,
        CancellationToken cancellationToken = default)
    {
        var lines = await cartService.GetLinesAsync(cancellationToken);
        var paymentInstructions = await paymentSettingsService.GetCurrentAsync(cancellationToken);
        var requiresLogin = user.Identity?.IsAuthenticated != true;
        var requiresCustomerAccount = user.Identity?.IsAuthenticated == true && !user.IsInRole(IdentitySeedData.CustomerRole);

        var checkoutInput = input ?? await BuildCheckoutInputAsync(user, cancellationToken);

        return new CheckoutPageViewModel
        {
            Checkout = checkoutInput,
            Items = lines,
            Summary = await cartService.GetSummaryAsync(cancellationToken),
            PaymentInstructions = paymentInstructions,
            RequiresLogin = requiresLogin,
            RequiresCustomerAccount = requiresCustomerAccount,
            CheckoutLoginPath = "/Account/Login?returnUrl=%2FCheckout"
        };
    }

    public async Task<OrderConfirmationViewModel> PlaceOrderAsync(
        ClaimsPrincipal user,
        CheckoutInputModel input,
        CancellationToken cancellationToken = default)
    {
        if (!user.IsInRole(IdentitySeedData.CustomerRole))
        {
            throw new InvalidOperationException("Only customer accounts can place orders through the storefront checkout.");
        }

        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new InvalidOperationException("A signed-in customer account is required to place an order.");
        }

        var customer = await userManager.Users.SingleAsync(existingUser => existingUser.Id == userId, cancellationToken);
        var lines = await cartService.GetLinesAsync(cancellationToken);
        if (lines.Count == 0)
        {
            throw new InvalidOperationException("Cannot create an order from an empty cart.");
        }

        var summary = await cartService.GetSummaryAsync(cancellationToken);
        var paymentInstructions = await paymentSettingsService.GetCurrentAsync(cancellationToken);
        var timestamp = DateTimeOffset.UtcNow;
        var orderNumber = $"MHK-{timestamp:yyMMddHHmmssfff}";
        var trackingNumber = $"TRK-{timestamp:MMddHHmmssfff}";

        var order = new Order
        {
            CustomerId = customer.Id,
            OrderNumber = orderNumber,
            TrackingNumber = trackingNumber,
            CustomerName = input.CustomerName,
            CustomerEmail = input.CustomerEmail,
            Organization = input.Organization,
            Department = input.Department,
            Phone = input.Phone,
            TaxId = input.TaxId,
            AddressLine1 = input.AddressLine1,
            City = input.City,
            Region = input.Region,
            PostalCode = input.PostalCode,
            Country = input.Country,
            PaymentMethod = input.PaymentMethod,
            Status = "Awaiting Payment Confirmation",
            ShipmentStatus = "Pending finance validation",
            ProcurementNotes = "Order created from storefront checkout and awaiting payment confirmation.",
            OrderNotes = input.OrderNotes ?? string.Empty,
            PaymentInstructionSnapshot = $"{paymentInstructions.Title}\n{paymentInstructions.BankName}\n{paymentInstructions.AccountTitle}\n{paymentInstructions.AccountNumber}\n{paymentInstructions.TransferNote}",
            Subtotal = summary.Subtotal,
            ShippingCost = summary.Shipping,
            TaxAmount = summary.Tax,
            DiscountAmount = summary.Discount,
            Total = summary.Total,
            PlacedAtUtc = timestamp,
            EstimatedDeliveryUtc = timestamp.AddDays(4)
        };

        foreach (var line in lines)
        {
            order.Items.Add(new OrderItem
            {
                ProductId = line.ProductId,
                ProductName = line.Name,
                ProductSku = line.Sku,
                Quantity = line.Quantity,
                UnitPrice = line.UnitPrice
            });
        }

        order.TimelineEvents.Add(new OrderTimelineEvent
        {
            Status = "Created",
            Title = "Order placed",
            Description = "Checkout completed and payment instructions were issued to the customer.",
            EventUtc = timestamp
        });

        order.TimelineEvents.Add(new OrderTimelineEvent
        {
            Status = "Finance",
            Title = "Awaiting manual payment confirmation",
            Description = "Finance verification is pending before procurement and dispatch can begin.",
            EventUtc = timestamp.AddMinutes(5)
        });

        dbContext.Orders.Add(order);

        var products = await dbContext.Products
            .Where(product => lines.Select(line => line.ProductId).Contains(product.Id))
            .ToListAsync(cancellationToken);

        foreach (var product in products)
        {
            var line = lines.Single(currentLine => currentLine.ProductId == product.Id);
            product.StockQuantity = Math.Max(product.StockQuantity - line.Quantity, 0);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await cartService.ClearAsync(cancellationToken);

        await notificationService.NotifyAdminAsync(
            "Order",
            $"New order {order.OrderNumber}",
            $"{order.CustomerName} placed an order totalling {order.Total:C}.",
            $"/admin/orders/{order.Id}",
            order.Id,
            cancellationToken: cancellationToken);

        await notificationService.NotifyUserAsync(
            customer.Id,
            "Order",
            $"Order {order.OrderNumber} created",
            $"Your order is now awaiting payment confirmation. Tracking reference: {order.TrackingNumber}.",
            $"/Account/Orders/{order.Id}",
            order.Id,
            cancellationToken);

        await SendOrderEmailsAsync(order, paymentInstructions, cancellationToken);

        return new OrderConfirmationViewModel
        {
            OrderNumber = order.OrderNumber,
            TrackingNumber = order.TrackingNumber,
            CustomerName = order.CustomerName,
            PaymentInstructions = paymentInstructions
        };
    }

    public async Task<CustomerOrdersViewModel> GetCustomerOrdersAsync(ClaimsPrincipal user, CancellationToken cancellationToken = default)
    {
        var customerId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(customerId))
        {
            return new CustomerOrdersViewModel();
        }

        var orders = (await GetOrdersQuery()
                .Where(order => order.CustomerId == customerId)
                .ToListAsync(cancellationToken))
            .OrderByDescending(order => order.PlacedAtUtc)
            .ToList();

        return new CustomerOrdersViewModel
        {
            Orders = orders.Select(MapTrackedOrder).ToArray()
        };
    }

    public async Task<TrackedOrderViewModel?> GetCustomerOrderAsync(ClaimsPrincipal user, int orderId, CancellationToken cancellationToken = default)
    {
        var customerId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(customerId))
        {
            return null;
        }

        var order = await GetOrdersQuery()
            .SingleOrDefaultAsync(existingOrder => existingOrder.Id == orderId && existingOrder.CustomerId == customerId, cancellationToken);

        return order is null ? null : MapTrackedOrder(order);
    }

    public async Task<TrackOrderLookupViewModel> GetTrackingAsync(string? trackingNumber, CancellationToken cancellationToken = default)
    {
        TrackedOrderViewModel? mappedOrder = null;

        if (!string.IsNullOrWhiteSpace(trackingNumber))
        {
            var order = await GetOrdersQuery()
                .SingleOrDefaultAsync(existingOrder => existingOrder.TrackingNumber == trackingNumber, cancellationToken);

            if (order is not null)
            {
                mappedOrder = MapTrackedOrder(order);
            }
        }

        return new TrackOrderLookupViewModel
        {
            TrackingNumber = trackingNumber ?? string.Empty,
            Order = mappedOrder
        };
    }

    public async Task<IReadOnlyList<TrackedOrderViewModel>> GetRecentOrdersAsync(
        string? customerId = null,
        int take = 3,
        CancellationToken cancellationToken = default)
    {
        var query = GetOrdersQuery();
        if (!string.IsNullOrWhiteSpace(customerId))
        {
            query = query.Where(order => order.CustomerId == customerId);
        }

        var orders = (await query
                .ToListAsync(cancellationToken))
            .OrderByDescending(order => order.PlacedAtUtc)
            .Take(take)
            .ToList();

        return orders.Select(MapTrackedOrder).ToArray();
    }

    private IQueryable<Order> GetOrdersQuery() =>
        dbContext.Orders
            .Include(order => order.Items)
            .Include(order => order.TimelineEvents);

    private async Task<CheckoutInputModel> BuildCheckoutInputAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return new CheckoutInputModel();
        }

        var currentUser = await userManager.Users.SingleAsync(existingUser => existingUser.Id == userId, cancellationToken);
        return new CheckoutInputModel
        {
            CustomerName = currentUser.FullName,
            CustomerEmail = currentUser.Email ?? string.Empty,
            Organization = currentUser.Organization ?? string.Empty,
            Department = currentUser.Department ?? string.Empty,
            Phone = currentUser.PhoneNumber ?? string.Empty,
            TaxId = string.Empty,
            AddressLine1 = currentUser.AddressLine1 ?? string.Empty,
            City = currentUser.City ?? string.Empty,
            Region = currentUser.Region ?? string.Empty,
            PostalCode = currentUser.PostalCode ?? string.Empty,
            Country = currentUser.Country ?? "Pakistan",
            PaymentMethod = "Manual Bank Transfer",
            OrderNotes = string.Empty
        };
    }

    private async Task SendOrderEmailsAsync(Order order, PaymentInstructionsViewModel paymentInstructions, CancellationToken cancellationToken)
    {
        var customerBody = $"""
            <h2>Order Confirmation - {order.OrderNumber}</h2>
            <p>Dear {order.CustomerName}, your order has been placed successfully.</p>
            <p>Tracking Number: <strong>{order.TrackingNumber}</strong></p>
            <p>{paymentInstructions.OrderConfirmationNote}</p>
            <p><strong>{paymentInstructions.Title}</strong><br/>
            {paymentInstructions.BankName}<br/>
            {paymentInstructions.AccountTitle}<br/>
            {paymentInstructions.AccountNumber}</p>
            """;

        var adminBody = $"""
            <h2>New Order Received</h2>
            <p>Order {order.OrderNumber} has been created by {order.CustomerName}.</p>
            <p>Total: <strong>{order.Total:C}</strong></p>
            <p>Open admin order detail: /admin/orders/{order.Id}</p>
            """;

        await emailService.SendAsync(order.CustomerEmail, $"MHK Surginova Order {order.OrderNumber}", customerBody, cancellationToken);
        await emailService.SendAsync(IdentitySeedData.AdminEmail, $"New Order {order.OrderNumber}", adminBody, cancellationToken);
    }

    private static TrackedOrderViewModel MapTrackedOrder(Order order) =>
        new()
        {
            Id = order.Id,
            OrderNumber = order.OrderNumber,
            TrackingNumber = order.TrackingNumber,
            CustomerName = order.CustomerName,
            Organization = order.Organization,
            TaxId = order.TaxId,
            Status = order.Status,
            ShipmentStatus = order.ShipmentStatus,
            PlacedAtUtc = order.PlacedAtUtc,
            EstimatedDeliveryUtc = order.EstimatedDeliveryUtc,
            Summary = new OrderSummaryViewModel
            {
                Subtotal = order.Subtotal,
                Shipping = order.ShippingCost,
                Tax = order.TaxAmount,
                Discount = order.DiscountAmount
            },
            Items = order.Items
                .Select(item => new CartLineViewModel
                {
                    ProductId = item.ProductId,
                    Name = item.ProductName,
                    Sku = item.ProductSku,
                    CategoryName = "Catalog",
                    CategoryRouteKey = string.Empty,
                    ImageUrl = string.Empty,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice,
                    StockQuantity = 0,
                    Badge = "Order Item"
                })
                .ToArray(),
            Timeline = order.TimelineEvents
                .OrderBy(timeline => timeline.EventUtc)
                .Select(timeline => new TrackingEventViewModel(
                    timeline.EventUtc,
                    timeline.Title,
                    timeline.Description,
                    timeline.Status))
                .ToArray()
        };
}
