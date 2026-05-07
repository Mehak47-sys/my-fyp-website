using MhkSurginova.Web.Models.Identity;
using System.ComponentModel.DataAnnotations;

namespace MhkSurginova.Web.Models.Domain;

public sealed class Review
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    [MaxLength(450)]
    [Required]
    public string CustomerId { get; set; } = string.Empty;

    [MaxLength(120)]
    [Required]
    public string CustomerName { get; set; } = string.Empty;

    [Range(1, 5)]
    public int Rating { get; set; }

    [MaxLength(140)]
    [Required]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1200)]
    [Required]
    public string Comment { get; set; } = string.Empty;

    [MaxLength(40)]
    [Required]
    public string Status { get; set; } = "Pending";

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? ModeratedAtUtc { get; set; }

    public Product Product { get; set; } = null!;

    public ApplicationUser Customer { get; set; } = null!;
}
