using System.ComponentModel.DataAnnotations;

namespace MhkSurginova.Web.Models.Domain;

public sealed class Category
{
    public int Id { get; set; }

    [MaxLength(64)]
    [Required]
    public string RouteKey { get; set; } = string.Empty;

    [MaxLength(120)]
    [Required]
    public string Name { get; set; } = string.Empty;

    [MaxLength(160)]
    [Required]
    public string Headline { get; set; } = string.Empty;

    [MaxLength(400)]
    [Required]
    public string Summary { get; set; } = string.Empty;

    [MaxLength(600)]
    [Required]
    public string HeroDescription { get; set; } = string.Empty;

    [MaxLength(2048)]
    [Required]
    public string ImageUrl { get; set; } = string.Empty;

    [MaxLength(64)]
    [Required]
    public string AccentIcon { get; set; } = string.Empty;

    public bool Featured { get; set; }

    public int DisplayOrder { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
}
