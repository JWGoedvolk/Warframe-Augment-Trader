using Microsoft.AspNetCore.Antiforgery;
using Microsoft.Extensions.Logging;
using WarframeAugmentTrader.API;
using WarframeAugmentTrader.Core.Services;
using WarframeAugmentTrader.Services;

var builder = WebApplication.CreateBuilder(args);

// Require upload requests to include a token issued by this app.
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
});

// Register shared Core services as singletons.
// The market client and item catalogue are shared across web requests.
builder.Services.AddSingleton<ItemManager>();
builder.Services.AddSingleton<WarframeMarketClient>();
builder.Services.AddSingleton<BulkSearchService>();

// Configure logging for the ASP project
builder.Logging.AddSimpleConsole(options =>
{
    options.TimestampFormat = "yyyy-MM-dd HH:mm:ss ";
    options.IncludeScopes = true;
    options.SingleLine = true;
});

var app = builder.Build();

// Load the catalogue once so the market client can attach item details
// to order responses. This requires Warframe Market to be reachable at startup.
var itemManager = app.Services.GetRequiredService<ItemManager>();
var market = app.Services.GetRequiredService<WarframeMarketClient>();

var items = await market.AsyncGetItems();
itemManager.LoadItems(items);

// Rewrite "/" to the default file, then serve files from wwwroot.
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAntiforgery();

#region Endpoint Mapping
app.MapGet(
    "api/antiforgery",
    (HttpContext context, IAntiforgery antiforgery) =>
{
    var tokens = antiforgery.GetAndStoreTokens(context);
    return Results.Ok(new
    {
        requestToken = tokens.RequestToken
    });
});

app.MapGet("/health", (ILogger<Program> logger) =>
{
    logger.LogInformation("Health check requested");

    return Results.Ok(new
    {
        status = "ok",
        service = "WarframeAugmentTrader"
    });
});

app.MapGet("/api/items", (string? query, ItemManager itemManager) =>
{
    // Wait for 2 characters before searching to avoid returning too many results.
    if (string.IsNullOrWhiteSpace(query) || query.Length < 2)
    {
        return Results.Ok(Array.Empty<object>());
    }

    string searchTerm = query.Trim();
    var matches = itemManager.Items.Values
        .Where(item =>
            item.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
            item.Slug.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
        .OrderBy(item =>
            item.Name.StartsWith(searchTerm, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
        .ThenBy(item => item.Name)
        .Take(10)
        .Select(item => new
        {
            item.Name,
            item.Slug
        })
        .ToArray();
    return Results.Ok(matches);
});

// GET /api/items/{slug}/top-orders
app.MapGet(
    "/api/items/{slug}/top-orders",
    async (
        string slug,
        ItemManager itemManager,
        WarframeMarketClient market,
        ILogger<Program> logger) =>
{
    // Reject unknown slugs before making an external API request.
    var item = itemManager.GetItemFromSlug(slug);

    if (item is null)
    {
        logger.LogWarning("No catalogue item found for slug {ItemSlug}", slug);

        return Results.NotFound(new
        {
            error = $"No item found with slug '{slug}'."
        });
    }

    logger.LogInformation("Fetching top orders for {ItemSlug}", slug);

    var topOrders = await market.GetTopOrdersForItem(slug);

    // ASP.NET Core serializes this result as JSON.
    return Results.Ok(topOrders);
});

app.MapPost(
    "api/search/bulk",
    async (IFormFile file, BulkSearchService bulkSearch) =>
{
    if (file.Length == 0)
    {
        return Results.BadRequest(new { error = "Choose a non-empty CSV file to upload." });
    }
    if (file.Length > 1_000_000)
    {
        return Results.BadRequest(new { error = "CSV file is too large. Limit is 1 MB." });
    }
    if (!Path.GetExtension(file.FileName).Equals(".csv", StringComparison.OrdinalIgnoreCase))
    {
        return Results.BadRequest(new { error = "Choose a .csv file." });
    }

    try
    {
        using var stream = file.OpenReadStream();
        var outcome = await bulkSearch.SearchCsvAsync(stream);
        return Results.Ok(outcome);
    }
    catch (InvalidDataException exception)
    {
        return Results.BadRequest(new { error = exception.Message });
    }
});
#endregion

app.Run();