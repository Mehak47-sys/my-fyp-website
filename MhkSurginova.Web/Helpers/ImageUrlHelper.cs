namespace MhkSurginova.Web.Helpers;

public static class ImageUrlHelper
{
    public static string ResolveImageUrl(string imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
        {
            return string.Empty;
        }

        var trimmed = imageUrl.Trim();
        if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith('/'))
        {
            return trimmed;
        }

        if (trimmed.StartsWith("~/", StringComparison.Ordinal))
        {
            return trimmed[1..];
        }

        // Preserve path separators while escaping individual segments (so "categories/file.jpg" becomes "/images/categories/file.jpg")
        var segments = trimmed.Split('/');
        for (var i = 0; i < segments.Length; i++)
        {
            segments[i] = Uri.EscapeDataString(segments[i]);
        }

        return "/images/" + string.Join('/', segments);
    }
}
