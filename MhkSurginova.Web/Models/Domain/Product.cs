using System.ComponentModel.DataAnnotations;

namespace MhkSurginova.Web.Models.Domain;

public sealed class Product
{
    public int Id { get; set; }

    public int CategoryId { get; set; }

    [MaxLength(32)]
    [Required]
    public string Sku { get; set; } = string.Empty;

    [MaxLength(120)]
    [Required]
    public string Slug { get; set; } = string.Empty;

    [MaxLength(160)]
    [Required]
    public string Name { get; set; } = string.Empty;

    [MaxLength(120)]
    [Required]
    public string Badge { get; set; } = string.Empty;

    [MaxLength(260)]
    [Required]
    public string ShortDescription { get; set; } = string.Empty;

    [MaxLength(1400)]
    [Required]
    public string LongDescription { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public decimal? CompareAtPrice { get; set; }

    public int StockQuantity { get; set; }

    [MaxLength(120)]
    [Required]
    public string Brand { get; set; } = string.Empty;

    [MaxLength(160)]
    [Required]
    public string Material { get; set; } = string.Empty;

    [MaxLength(160)]
    [Required]
    public string SterilizationMethod { get; set; } = string.Empty;

    [MaxLength(260)]
    [Required]
    public string ComplianceNotes { get; set; } = string.Empty;

    [MaxLength(500)]
    [Required]
    public string ClinicalApplication { get; set; } = string.Empty;

    [MaxLength(500)]
    [Required]
    public string Highlights { get; set; } = string.Empty;

    [MaxLength(220)]
    [Required]
    public string Packaging { get; set; } = string.Empty;

    public int LeadTimeDays { get; set; }

    public bool Featured { get; set; }

    [MaxLength(2048)]
    [Required]
    public string ImageUrl { get; set; } = string.Empty;

    [MaxLength(1024)]
    public string? VideoUrl { get; set; }

    [MaxLength(1024)]
    public string? ExternalLink { get; set; }

    public Category Category { get; set; } = null!;

    public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();

    public ICollection<Review> Reviews { get; set; } = new List<Review>();
}
