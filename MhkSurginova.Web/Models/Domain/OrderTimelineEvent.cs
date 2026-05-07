using System.ComponentModel.DataAnnotations;

namespace MhkSurginova.Web.Models.Domain;

public sealed class OrderTimelineEvent
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    [MaxLength(60)]
    [Required]
    public string Status { get; set; } = string.Empty;

    [MaxLength(120)]
    [Required]
    public string Title { get; set; } = string.Empty;

    [MaxLength(300)]
    [Required]
    public string Description { get; set; } = string.Empty;

    public DateTimeOffset EventUtc { get; set; }

    public Order Order { get; set; } = null!;
}
