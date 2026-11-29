using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace Wishlist.Services;

public record PageInfo(string? Title, string? ImageUrl, decimal? Price, string? Currency);

/// <summary>
/// Best-effort "auto-fill": downloads the product page (through a public CORS proxy, because browsers
/// can't read other sites directly) and looks for Open Graph / schema.org data.
/// Many shops block this, so every field can also be typed in by hand.
/// </summary>
public class MetadataService
{
    private static readonly string[] Proxies =
    {
        "https://api.allorigins.win/raw?url=",
        "https://corsproxy.io/?url="
    };

    private readonly HttpClient _http;

    public MetadataService(HttpClient http) => _http = http;

    public async Task<PageInfo?> FetchAsync(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var pageUri)) return null;

        foreach (var proxy in Proxies)
        {
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(12));
                var html = await _http.GetStringAsync(proxy + Uri.EscapeDataString(url), cts.Token);
                if (string.IsNullOrWhiteSpace(html)) continue;

                var info = Parse(html, pageUri);
                if (info.Title != null || info.ImageUrl != null || info.Price != null) return info;
            }
            catch
            {
                // try next proxy
            }
        }
        return null;
    }

    private static PageInfo Parse(string html, Uri pageUri)
    {
        var title = Meta(html, "og:title", "twitter:title");
        if (title == null)
        {
            var t = Regex.Match(html, @"<title[^>]*>(.*?)</title>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            if (t.Success) title = WebUtility.HtmlDecode(t.Groups[1].Value.Trim());
        }

        var image = Meta(html, "og:image:secure_url", "og:image", "twitter:image", "twitter:image:src");
        if (image != null && Uri.TryCreate(pageUri, image, out var abs)) image = abs.ToString();

        var priceText = Meta(html, "product:price:amount", "og:price:amount", "product:sale_price:amount");
        var currency = Meta(html, "product:price:currency", "og:price:currency");

        if (priceText == null)
        {
            var m = Regex.Match(html, "\"price\"\\s*:\\s*\"?([0-9]+(?:[.,][0-9]+)*)\"?");
            if (m.Success) priceText = m.Groups[1].Value;
        }
        if (currency == null)
        {
            var m = Regex.Match(html, "\"priceCurrency\"\\s*:\\s*\"([A-Za-z]{3})\"");
            if (m.Success) currency = m.Groups[1].Value.ToUpperInvariant();
        }

        return new PageInfo(title, image, ParsePrice(priceText), currency);
    }

    private static string? Meta(string html, params string[] keys)
    {
        foreach (var key in keys)
        {
            var k = Regex.Escape(key);
            var m = Regex.Match(html,
                "<meta[^>]+(?:property|name|itemprop)\\s*=\\s*[\"']" + k + "[\"'][^>]*content\\s*=\\s*[\"']([^\"']*)[\"']",
                RegexOptions.IgnoreCase);
            if (!m.Success)
                m = Regex.Match(html,
                    "<meta[^>]+content\\s*=\\s*[\"']([^\"']*)[\"'][^>]*(?:property|name|itemprop)\\s*=\\s*[\"']" + k + "[\"']",
                    RegexOptions.IgnoreCase);

            if (m.Success && !string.IsNullOrWhiteSpace(m.Groups[1].Value))
                return WebUtility.HtmlDecode(m.Groups[1].Value.Trim());
        }
        return null;
    }

    /// <summary>Understands "29,99", "29.99", "1.299,00" and "1,299.00".</summary>
    public static decimal? ParsePrice(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        var t = new string(text.Where(c => char.IsDigit(c) || c == '.' || c == ',').ToArray());
        if (t.Length == 0) return null;

        var lastComma = t.LastIndexOf(',');
        var lastDot = t.LastIndexOf('.');

        if (lastComma >= 0 && lastDot >= 0)
        {
            // the separator that comes last is the decimal one
            t = lastComma > lastDot
                ? t.Replace(".", "").Replace(',', '.')
                : t.Replace(",", "");
        }
        else if (lastComma >= 0)
        {
            t = (t.Length - lastComma - 1 <= 2) ? t.Replace(',', '.') : t.Replace(",", "");
        }

        return decimal.TryParse(t, NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : null;
    }
}
