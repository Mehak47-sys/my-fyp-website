using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using MhkSurginova.Web.Models.Domain;

namespace MhkSurginova.Web.Models.Identity;

public sealed class ApplicationUser : IdentityUser
{
    [MaxLength(32)]
    [Required]
    public string Role { get; set; } = "Customer";

    [MaxLength(120)]
    [Required]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(160)]
    public string? Organization { get; set; }

    [MaxLength(160)]
    public string? Department { get; set; }

    [MaxLength(200)]
    public string? AddressLine1 { get; set; }

    [MaxLength(120)]
    public string? City { get; set; }

    [MaxLength(120)]
    public string? Region { get; set; }

    [MaxLength(30)]
    public string? PostalCode { get; set; }

    [MaxLength(120)]
    public string? Country { get; set; }

    public ICollection<MhkSurginova.Web.Models.Domain.Cart> Carts { get; set; } = new List<MhkSurginova.Web.Models.Domain.Cart>();

    public ICollection<Order> Orders { get; set; } = new List<Order>();

    public ICollection<Review> Reviews { get; set; } = new List<Review>();

    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
