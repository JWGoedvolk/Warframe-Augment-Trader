namespace WarframeAugmentTrader.Models;

public class Item(
    string? id,
    string? name,
    string? slug,
    List<string?>? tags)
{
    public string Id { get; set; } = id ?? "";
    public string Name { get; set; } = name ?? "";
    public string Slug { get; set; } = slug ?? "";
    public List<string?>? Tags { get; set; } = tags;

}
