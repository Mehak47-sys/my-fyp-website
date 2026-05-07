using System.ComponentModel.DataAnnotations;

namespace MhkSurginova.Web.Models.Domain;

public sealed class AdminProfile
{
    public int Id { get; set; }

    [MaxLength(120)]
    [Required]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(120)]
    [Required]
    public string Title { get; set; } = string.Empty;

    [EmailAddress]
    [MaxLength(160)]
    [Required]
    public string Email { get; set; } = string.Empty;

    [MaxLength(40)]
    [Required]
    public string Phone { get; set; } = string.Empty;

    [MaxLength(120)]
    [Required]
    public string Location { get; set; } = string.Empty;

    [MaxLength(200)]
    [Required]
    public string PreferredRegion { get; set; } = string.Empty;

    [MaxLength(600)]
    [Required]
    public string Bio { get; set; } = string.Empty;
}
