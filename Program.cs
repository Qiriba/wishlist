using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Wishlist;
using Wishlist.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<GitHubStore>();
builder.Services.AddScoped<MetadataService>();

await builder.Build().RunAsync();
