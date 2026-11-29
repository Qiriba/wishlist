namespace Wishlist.Models;

public class WishlistItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public string Url { get; set; } = "";
    public string? ImageUrl { get; set; }
    public decimal? Price { get; set; }
    public string Currency { get; set; } = "EUR";
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}

public class WishlistData
{
    public List<WishlistItem> Items { get; set; } = new();
}
