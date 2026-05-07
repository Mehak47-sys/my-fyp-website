using MhkSurginova.Web.Models.Identity;
using System.ComponentModel.DataAnnotations;

namespace MhkSurginova.Web.Models.Domain;

public sealed class Notification
{
    public int Id { get; set; }

    [MaxLength(450)]
    public string? UserId { get; set; }

    [MaxLength(40)]
    [Required]
    public string Audience { get; set; } = string.Empty;

    [MaxLength(40)]
    [Required]
    public string Type { get; set; } = string.Empty;

    [MaxLength(160)]
    [Required]
    public string Title { get; set; } = string.Empty;

    [MaxLength(800)]
    [Required]
    public string Message { get; set; } = string.Empty;

    [MaxLength(260)]
    [Required]
    public string LinkPath { get; set; } = string.Empty;

    public bool IsRead { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? ReadAtUtc { get; set; }

    public int? OrderId { get; set; }

    public int? ReviewId { get; set; }

    public ApplicationUser? User { get; set; }

    public Order? Order { get; set; }

    public Review? Review { get; set; }
}
