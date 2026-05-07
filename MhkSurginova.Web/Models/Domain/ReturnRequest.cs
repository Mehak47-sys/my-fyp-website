using System.ComponentModel.DataAnnotations;

namespace MhkSurginova.Web.Models.Domain;

public sealed class ReturnRequest
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    [MaxLength(260)]
    [Required]
    public string Reason { get; set; } = string.Empty;

    [MaxLength(60)]
    [Required]
    public string Status { get; set; } = string.Empty;

    public DateTimeOffset RequestedAtUtc { get; set; }

    [MaxLength(260)]
    [Required]
    public string ResolutionNotes { get; set; } = string.Empty;

    public Order Order { get; set; } = null!;
}
