using WarframeAugmentTrader.API;
using WarframeAugmentTrader.Models;
using WarframeAugmentTrader.Services;
using Microsoft.Extensions.Logging;

#region Variables And Startup
//Creating and setting up a console logger
#region Logger
using var loggerFactory = LoggerFactory.Create(builder =>
{
    builder.AddSimpleConsole(options =>
    {
        options.TimestampFormat = "yyyy-MM-dd HH:mm:ss ";
        options.IncludeScopes = true;
        options.SingleLine = true;
    });

    builder.Configure(options =>
    {
        options.ActivityTrackingOptions = ActivityTrackingOptions.SpanId | ActivityTrackingOptions.TraceId | ActivityTrackingOptions.ParentId;
    });
});
var logger = loggerFactory.CreateLogger("WarframeTrader");
#endregion

logger.LogInformation("Starting Warframe Trader...");
ItemManager itemManager = new ItemManager(loggerFactory.CreateLogger<ItemManager>());
WarframeMarketClient market = new WarframeMarketClient(itemManager, loggerFactory.CreateLogger<WarframeMarketClient>());
var items = await market.AsyncGetItems();
itemManager.LoadItems(items);

CsvServices csvServices = new CsvServices(itemManager, logger);
MarketAnalyzer marketAnalyzer = new MarketAnalyzer(itemManager, logger);
#endregion

var topOrders = await market.GetTopOrdersFromSearchFile(csvServices.SearchItems);
Console.WriteLine("");
Console.WriteLine("Top Orders Analysis:");
foreach (var order in topOrders)
{
    marketAnalyzer.AnalyzeTopOrder(order);
}