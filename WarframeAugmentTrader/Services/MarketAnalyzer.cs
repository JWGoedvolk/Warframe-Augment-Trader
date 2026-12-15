using WarframeAugmentTrader.Models;
using Microsoft.Extensions.Logging;

namespace WarframeAugmentTrader.Services;

public class MarketAnalyzer
{
    private readonly ILogger _logger;
    ItemManager _itemManager;
    
    public MarketAnalyzer(ItemManager itemManager, ILogger logger)
    {
        _itemManager = itemManager;
        _logger = logger;
    }
    
    public void AnalyzeTopOrder(TopOrders topOrder)
    {
        string orderedItemId = "";
        if (topOrder.Sell.Count == 0 && topOrder.Buy.Count == 0)
        {
            _logger.LogWarning("Top orders provided contains no buy or sell orders");
            return;
        }

        if (topOrder.Sell.Count == 0)
        {
            orderedItemId = topOrder.Buy[0].Id;
        }
        else
        {
            orderedItemId = topOrder.Sell[0].Id;
        }

        var item = topOrder.OrderedItem;
        if (item == null)
        {
            _logger.LogWarning($"Item with ID '{orderedItemId}' not found.");
            return;
        }

        Console.WriteLine($"Top orders for {item.Name}: ");
        if (topOrder.Sell.Count > 0)
        {
            Console.WriteLine("  Sell:");
            var avgSellPrice = 0;
            var avgSellQuantity = 0;
            var totalSellPrice = 0;
            var totalSellQuantity = 0;
            foreach (MarketOrder order in topOrder.Sell)
            {
                totalSellPrice += order.Platinum;
                totalSellQuantity += order.Quantity;
            }
            avgSellPrice = totalSellPrice / topOrder.Sell.Count;
            avgSellQuantity = totalSellQuantity / topOrder.Sell.Count;

            Console.WriteLine($"    Average Price: {avgSellPrice}");
            Console.WriteLine($"    Average Quantity: {avgSellQuantity}");
        }
        if (topOrder.Buy.Count > 0)
        {
            Console.WriteLine("  Buy:");
            var avgBuyPrice = 0;
            var avgBuyQuantity = 0;
            var totalBuyPrice = 0;
            var totalBuyQuantity = 0;
            foreach (MarketOrder order in topOrder.Buy)
            {
                totalBuyPrice += order.Platinum;
                totalBuyQuantity += order.Quantity;
            }
            avgBuyPrice = totalBuyPrice / topOrder.Buy.Count;
            avgBuyQuantity = totalBuyQuantity / topOrder.Buy.Count;

            Console.WriteLine($"    Average Price: {avgBuyPrice}");
            Console.WriteLine($"    Average Quantity: {avgBuyQuantity}");
        }
    }
}
