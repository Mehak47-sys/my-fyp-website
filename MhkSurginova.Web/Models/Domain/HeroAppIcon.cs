using System.ComponentModel.DataAnnotations;

namespace MhkSurginova.Web.Models.Domain;

public sealed class HeroAppIcon
{
    public int Id { get; set; }

    [MaxLength(80)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(40)]
    public string PlatformKey { get; set; } = string.Empty;

    [MaxLength(1024)]
    public string IconUrl { get; set; } = string.Empty;

    [MaxLength(1024)]
    public string LinkUrl { get; set; } = string.Empty;

    [MaxLength(24)]
    public string AccentColor { get; set; } = string.Empty;

    public int DisplayOrder { get; set; }

    public bool IsActive { get; set; } = true;
}
