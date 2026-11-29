using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Wishlist.Models;

namespace Wishlist.Services;

public class GitHubSettings
{
    /// <summary>"owner/repo"</summary>
    public string Repo { get; set; } = "";
    public string Branch { get; set; } = "main";
    public string Token { get; set; } = "";
}

/// <summary>
/// Owner-only storage: reads and writes data/wishlist.json in the GitHub repo through the GitHub API.
/// Settings (including the token) are kept only in this browser's localStorage.
/// </summary>
public class GitHubStore
{
    public const string DataPath = "wwwroot/data/wishlist.json";
    private const string StorageKey = "wishlist.owner";

    private readonly HttpClient _http;
    private readonly IJSRuntime _js;
    private readonly NavigationManager _nav;
    private string? _sha;

    public GitHubStore(HttpClient http, IJSRuntime js, NavigationManager nav)
    {
        _http = http;
        _js = js;
        _nav = nav;
    }

    // ---- settings (browser localStorage) ----

    public async Task<GitHubSettings> LoadSettingsAsync()
    {
        GitHubSettings? s = null;
        try
        {
            var raw = await _js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
            if (!string.IsNullOrEmpty(raw))
                s = JsonSerializer.Deserialize<GitHubSettings>(raw, AppJson.Options);
        }
        catch
        {
            // ignore broken or blocked storage
        }

        s ??= new GitHubSettings();
        if (string.IsNullOrWhiteSpace(s.Repo)) s.Repo = GuessRepo();
        if (string.IsNullOrWhiteSpace(s.Branch)) s.Branch = "main";
        return s;
    }

    public async Task SaveSettingsAsync(GitHubSettings s)
    {
        await _js.InvokeVoidAsync("localStorage.setItem", StorageKey, JsonSerializer.Serialize(s, AppJson.Options));
    }

    public async Task ClearSettingsAsync()
    {
        await _js.InvokeVoidAsync("localStorage.removeItem", StorageKey);
    }

    /// <summary>On https://owner.github.io/repo/ this returns "owner/repo".</summary>
    public string GuessRepo()
    {
        var uri = new Uri(_nav.BaseUri);
        const string suffix = ".github.io";
        if (!uri.Host.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) return "";

        var owner = uri.Host.Substring(0, uri.Host.Length - suffix.Length);
        var first = uri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return owner + "/" + (string.IsNullOrEmpty(first) ? uri.Host : first);
    }

    // ---- GitHub API ----

    private static HttpRequestMessage NewRequest(HttpMethod method, string url, GitHubSettings s)
    {
        var req = new HttpRequestMessage(method, url);
        req.Headers.Accept.ParseAdd("application/vnd.github+json");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", s.Token);
        return req;
    }

    private static string ContentsUrl(GitHubSettings s) =>
        $"https://api.github.com/repos/{s.Repo}/contents/{DataPath}";

    public async Task<WishlistData> ReadAsync(GitHubSettings s)
    {
        var url = ContentsUrl(s) + "?ref=" + Uri.EscapeDataString(s.Branch);
        using var req = NewRequest(HttpMethod.Get, url, s);
        using var resp = await _http.SendAsync(req);
        await EnsureOkAsync(resp);

        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        _sha = doc.RootElement.GetProperty("sha").GetString();

        var b64 = (doc.RootElement.GetProperty("content").GetString() ?? "").Replace("\n", "");
        var text = Encoding.UTF8.GetString(Convert.FromBase64String(b64));
        return JsonSerializer.Deserialize<WishlistData>(text, AppJson.Options) ?? new WishlistData();
    }

    public async Task WriteAsync(GitHubSettings s, WishlistData data, string commitMessage)
    {
        var json = JsonSerializer.Serialize(data, AppJson.Options) + "\n";
        var body = new Dictionary<string, object?>
        {
            ["message"] = commitMessage,
            ["content"] = Convert.ToBase64String(Encoding.UTF8.GetBytes(json)),
            ["branch"] = s.Branch
        };
        if (_sha != null) body["sha"] = _sha;

        using var req = NewRequest(HttpMethod.Put, ContentsUrl(s), s);
        req.Content = JsonContent.Create(body);
        using var resp = await _http.SendAsync(req);
        await EnsureOkAsync(resp);

        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        _sha = doc.RootElement.GetProperty("content").GetProperty("sha").GetString();
    }

    private static async Task EnsureOkAsync(HttpResponseMessage resp)
    {
        if (resp.IsSuccessStatusCode) return;

        var code = (int)resp.StatusCode;
        var hint = code switch
        {
            401 => "The token was rejected. Check that it is correct and has not expired.",
            403 => "The token is not allowed to do this. It needs 'Contents: Read and write' on this repository.",
            404 => "Repository or file not found. Check owner/repo and branch, and that the token has access to the repo.",
            409 or 422 => "The file changed on GitHub in the meantime. Reload the page and try again.",
            _ => "GitHub returned an error."
        };
        await Task.CompletedTask;
        throw new InvalidOperationException($"{hint} (HTTP {code})");
    }
}
