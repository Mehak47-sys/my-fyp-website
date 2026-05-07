using System.ComponentModel.DataAnnotations;

namespace MhkSurginova.Web.Models.Domain;

public sealed class SeoSetting
{
    public int Id { get; set; }

    [MaxLength(160)]
    [Required]
    public string PageKey { get; set; } = string.Empty;

    [MaxLength(160)]
    public string MetaTitle { get; set; } = string.Empty;

    [MaxLength(320)]
    public string MetaDescription { get; set; } = string.Empty;

    [MaxLength(500)]
    public string MetaKeywords { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
