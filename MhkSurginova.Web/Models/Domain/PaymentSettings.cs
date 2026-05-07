using System.ComponentModel.DataAnnotations;

namespace MhkSurginova.Web.Models.Domain;

public sealed class PaymentSettings
{
    public int Id { get; set; }

    [MaxLength(160)]
    [Required]
    public string PaymentInstructionTitle { get; set; } = string.Empty;

    [MaxLength(1500)]
    [Required]
    public string PaymentInstructionText { get; set; } = string.Empty;

    [MaxLength(160)]
    [Required]
    public string AccountTitle { get; set; } = string.Empty;

    [MaxLength(100)]
    [Required]
    public string AccountNumber { get; set; } = string.Empty;

    [MaxLength(160)]
    [Required]
    public string BankName { get; set; } = string.Empty;

    [MaxLength(800)]
    [Required]
    public string TransferNote { get; set; } = string.Empty;

    [MaxLength(800)]
    [Required]
    public string OrderConfirmationNote { get; set; } = string.Empty;

    [EmailAddress]
    [MaxLength(160)]
    [Required]
    public string SupportEmail { get; set; } = string.Empty;

    [MaxLength(40)]
    [Required]
    public string SupportPhone { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
