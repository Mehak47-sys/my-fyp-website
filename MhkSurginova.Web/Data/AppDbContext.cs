using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MhkSurginova.Web.Models.Identity;
using MhkSurginova.Web.Models.Domain;

namespace MhkSurginova.Web.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<AdminProfile> AdminProfiles => Set<AdminProfile>();

    public DbSet<Cart> Carts => Set<Cart>();

    public DbSet<CartItem> CartItems => Set<CartItem>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<HeroAppIcon> HeroAppIcons => Set<HeroAppIcon>();

    public DbSet<Notification> Notifications => Set<Notification>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    public DbSet<OrderTimelineEvent> OrderTimelineEvents => Set<OrderTimelineEvent>();

    public DbSet<PaymentSettings> PaymentSettings => Set<PaymentSettings>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<ProductImage> ProductImages => Set<ProductImage>();

    public DbSet<Review> Reviews => Set<Review>();

    public DbSet<ReturnRequest> ReturnRequests => Set<ReturnRequest>();

    public DbSet<SeoSetting> SeoSettings => Set<SeoSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Category>()
            .HasIndex(category => category.RouteKey)
            .IsUnique();

        modelBuilder.Entity<HeroAppIcon>()
            .HasIndex(icon => icon.PlatformKey)
            .IsUnique();

        modelBuilder.Entity<HeroAppIcon>()
            .HasIndex(icon => icon.DisplayOrder);

        modelBuilder.Entity<Product>()
            .HasIndex(product => product.Sku)
            .IsUnique();

        modelBuilder.Entity<Product>()
            .HasIndex(product => product.Slug)
            .IsUnique();

        modelBuilder.Entity<Product>()
            .Property(product => product.Price)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Product>()
            .Property(product => product.CompareAtPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Order>()
            .HasIndex(order => order.OrderNumber)
            .IsUnique();

        modelBuilder.Entity<Order>()
            .HasIndex(order => order.TrackingNumber)
            .IsUnique();

        modelBuilder.Entity<AdminProfile>()
            .HasIndex(profile => profile.Email)
            .IsUnique();

        modelBuilder.Entity<Order>()
            .Property(order => order.Subtotal)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Order>()
            .Property(order => order.ShippingCost)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Order>()
            .Property(order => order.TaxAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Order>()
            .Property(order => order.DiscountAmount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Order>()
            .Property(order => order.Total)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Cart>()
            .HasIndex(cart => cart.UserId)
            .IsUnique();

        modelBuilder.Entity<CartItem>()
            .HasIndex(item => new { item.CartId, item.ProductId })
            .IsUnique();

        modelBuilder.Entity<CartItem>()
            .Property(item => item.UnitPriceSnapshot)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PaymentSettings>()
            .HasIndex(setting => setting.Id)
            .IsUnique();

        modelBuilder.Entity<SeoSetting>()
            .HasIndex(setting => setting.PageKey)
            .IsUnique();

        modelBuilder.Entity<OrderItem>()
            .Property(item => item.UnitPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Category>()
            .HasMany(category => category.Products)
            .WithOne(product => product.Category)
            .HasForeignKey(product => product.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Product>()
            .HasMany(product => product.Images)
            .WithOne(image => image.Product)
            .HasForeignKey(image => image.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Product>()
            .HasMany(product => product.Reviews)
            .WithOne(review => review.Product)
            .HasForeignKey(review => review.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Cart>()
            .HasMany(cart => cart.Items)
            .WithOne(item => item.Cart)
            .HasForeignKey(item => item.CartId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CartItem>()
            .HasOne(item => item.Product)
            .WithMany()
            .HasForeignKey(item => item.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Order>()
            .HasMany(order => order.Items)
            .WithOne(item => item.Order)
            .HasForeignKey(item => item.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Order>()
            .HasMany(order => order.TimelineEvents)
            .WithOne(timeline => timeline.Order)
            .HasForeignKey(timeline => timeline.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Order>()
            .HasMany(order => order.ReturnRequests)
            .WithOne(request => request.Order)
            .HasForeignKey(request => request.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Order>()
            .HasMany(order => order.Notifications)
            .WithOne(notification => notification.Order)
            .HasForeignKey(notification => notification.OrderId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Order>()
            .HasOne(order => order.Customer)
            .WithMany(user => user.Orders)
            .HasForeignKey(order => order.CustomerId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Review>()
            .HasOne(review => review.Customer)
            .WithMany(user => user.Reviews)
            .HasForeignKey(review => review.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Notification>()
            .HasOne(notification => notification.User)
            .WithMany(user => user.Notifications)
            .HasForeignKey(notification => notification.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Notification>()
            .HasOne(notification => notification.Review)
            .WithMany()
            .HasForeignKey(notification => notification.ReviewId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Cart>()
            .HasOne(cart => cart.User)
            .WithMany(user => user.Carts)
            .HasForeignKey(cart => cart.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
