using System.Globalization;

namespace Wishlist.Services;

public static class Fmt
{
    public static string Price(decimal? price, string? currency)
    {
        if (price is null) return "No price";

        var n = price.Value.ToString("N2", CultureInfo.InvariantCulture); // 1,299.00
        var cur = (currency ?? "EUR").ToUpperInvariant();

        switch (cur)
        {
            case "EUR":
                // German style: 1.299,00 €
                return n.Replace(',', '_').Replace('.', ',').Replace('_', '.') + " €";
            case "USD":
                return "$" + n;
            case "GBP":
                return "£" + n;
            default:
                return n + " " + cur;
        }
    }

    public static bool IsHttpUrl(string? s) =>
        Uri.TryCreate(s, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttp || u.Scheme == Uri.UriSchemeHttps);
}
