using WarframeAugmentTrader.API;
using WarframeAugmentTrader.Models;
using WarframeAugmentTrader.Services;

ItemManager itemManager = new ItemManager();
CsvServices csvServices = new CsvServices(itemManager);
WarframeMarketClient market = new WarframeMarketClient(itemManager);
MarketAnalyzer marketAnalyzer = new MarketAnalyzer(itemManager);

var topOrders = await market.GetTopOrdersFromSearchFile(csvServices.SearchItems);
Console.WriteLine(topOrders);
foreach (var order in topOrders)
{
    marketAnalyzer.AnalyzeTopOrder(order);
}