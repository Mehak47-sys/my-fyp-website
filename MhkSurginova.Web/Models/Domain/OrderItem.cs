using System.ComponentModel.DataAnnotations;

namespace MhkSurginova.Web.Models.Domain;

public sealed class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public int ProductId { get; set; }

    [MaxLength(160)]
    [Required]
    public string ProductName { get; set; } = string.Empty;

    [MaxLength(32)]
    [Required]
    public string ProductSku { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public Order Order { get; set; } = null!;

    public Product? Product { get; set; }
}
