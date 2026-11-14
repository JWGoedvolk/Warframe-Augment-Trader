namespace WarframeAugmentTrader.Models;

public class MarketOrder
{
    public string Id { get; set; } = "";
    public string Type { get; set; } = "";
    public int Platinum { get; set; }
    public int Quantity { get; set; }
    public bool Visible { get; set; }
    public MarketUser? User { get; set; }
}
