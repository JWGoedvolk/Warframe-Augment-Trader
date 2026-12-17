using Microsoft.Extensions.Logging;
using WarframeAugmentTrader.Services;
using WarframeAugmentTrader.API;

var builder = WebApplication.CreateBuilder(args);

// Register shared Core services as singletons.
// The market client and item catalogue are shared across web requests.
builder.Services.AddSingleton<ItemManager>();
builder.Services.AddSingleton<WarframeMarketClient>();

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

#region Endpoint Mapping
app.MapGet("/health", (ILogger<Program> logger) =>
{
    logger.LogInformation("Health check requested");

    return Results.Ok(new
    {
        status = "ok",
        service = "WarframeAugmentTrader"
    });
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
#endregion

app.Run();