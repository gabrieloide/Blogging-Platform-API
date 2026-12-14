using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Blogging_Platform_API.Infrastructure;

public static partial class SlugGenerator
{
    [GeneratedRegex(@"[^a-z0-9\s-]")]
    private static partial Regex InvalidCharsRegex();

    [GeneratedRegex(@"[\s-]+")]
    private static partial Regex WhitespaceOrHyphenRegex();

    public static string GenerateSlug(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return "post";
        }

        var normalized = title.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();

        foreach (var c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(c);
            }
        }

        var slug = sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
        slug = InvalidCharsRegex().Replace(slug, string.Empty);
        slug = WhitespaceOrHyphenRegex().Replace(slug, "-").Trim('-');

        return string.IsNullOrEmpty(slug) ? "post" : slug;
    }
}
