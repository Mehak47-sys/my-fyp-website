using System.ComponentModel.DataAnnotations;
using MhkSurginova.Web.Models.Identity;

namespace MhkSurginova.Web.Models.Domain;

public sealed class Order
{
    public int Id { get; set; }

    [MaxLength(450)]
    public string? CustomerId { get; set; }

    [MaxLength(32)]
    [Required]
    public string OrderNumber { get; set; } = string.Empty;

    [MaxLength(32)]
    [Required]
    public string TrackingNumber { get; set; } = string.Empty;

    [MaxLength(120)]
    [Required]
    public string CustomerName { get; set; } = string.Empty;

    [EmailAddress]
    [MaxLength(160)]
    [Required]
    public string CustomerEmail { get; set; } = string.Empty;

    [MaxLength(160)]
    [Required]
    public string Organization { get; set; } = string.Empty;

    [MaxLength(160)]
    [Required]
    public string Department { get; set; } = string.Empty;

    [MaxLength(40)]
    [Required]
    public string Phone { get; set; } = string.Empty;

    [MaxLength(80)]
    [Required]
    public string TaxId { get; set; } = string.Empty;

    [MaxLength(200)]
    [Required]
    public string AddressLine1 { get; set; } = string.Empty;

    [MaxLength(120)]
    [Required]
    public string City { get; set; } = string.Empty;

    [MaxLength(120)]
    [Required]
    public string Region { get; set; } = string.Empty;

    [MaxLength(30)]
    [Required]
    public string PostalCode { get; set; } = string.Empty;

    [MaxLength(120)]
    [Required]
    public string Country { get; set; } = string.Empty;

    [MaxLength(60)]
    [Required]
    public string PaymentMethod { get; set; } = string.Empty;

    [MaxLength(60)]
    [Required]
    public string Status { get; set; } = string.Empty;

    [MaxLength(120)]
    [Required]
    public string ShipmentStatus { get; set; } = string.Empty;

    [MaxLength(400)]
    [Required]
    public string ProcurementNotes { get; set; } = string.Empty;

    [MaxLength(1000)]
    [Required]
    public string OrderNotes { get; set; } = string.Empty;

    [MaxLength(2000)]
    [Required]
    public string PaymentInstructionSnapshot { get; set; } = string.Empty;

    public decimal Subtotal { get; set; }

    public decimal ShippingCost { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal Total { get; set; }

    public DateTimeOffset PlacedAtUtc { get; set; }

    public DateTimeOffset EstimatedDeliveryUtc { get; set; }

    public ApplicationUser? Customer { get; set; }

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();

    public ICollection<OrderTimelineEvent> TimelineEvents { get; set; } = new List<OrderTimelineEvent>();

    public ICollection<ReturnRequest> ReturnRequests { get; set; } = new List<ReturnRequest>();

    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
