namespace WarframeAugmentTrader.Models;

public class TopOrders
{
    public Item OrderedItem { get; set; }
    public List<MarketOrder> Sell { get; set; } = new();
    public List<MarketOrder> Buy { get; set; } = new();
}
