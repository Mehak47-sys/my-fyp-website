using System.ComponentModel.DataAnnotations;

namespace MhkSurginova.Web.Models.Domain;

public sealed class ProductImage
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    [MaxLength(512)]
    [Required]
    public string ImageUrl { get; set; } = string.Empty;

    [MaxLength(180)]
    [Required]
    public string AltText { get; set; } = string.Empty;

    public int DisplayOrder { get; set; }

    public bool IsPrimary { get; set; }

    public Product Product { get; set; } = null!;
}
