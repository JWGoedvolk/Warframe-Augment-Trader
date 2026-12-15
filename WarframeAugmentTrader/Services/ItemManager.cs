using System.Text.Json;
using CsvHelper;
using WarframeAugmentTrader.Models;
using Microsoft.Extensions.Logging;

namespace WarframeAugmentTrader.Services;

/// <summary>
/// Manages item caching and lookups
/// </summary>
public class ItemManager
{
    private readonly ILogger _logger;

    private static string ItemFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "items.json"); // Path to the item file

    public Dictionary<string, Item> Items { get; } = new(StringComparer.OrdinalIgnoreCase); // A dictionary of the item name to its Item class
    
    public ItemManager(ILogger logger)
    {
        _logger = logger;
        _logger.LogInformation("A new ItemManger instance has been created.");
    }

    public void LoadItems(IEnumerable<Item> items)
    {
        _logger.LogInformation("Starting item loading");
        _logger.LogInformation($"Loading {items.Count()} items");
        Items.Clear();
        foreach (var item in items)
        {
            if (string.IsNullOrWhiteSpace(item.Name))
            {
                _logger.LogWarning($"Skipping item with no name: {item.Id}");
                continue; // Skip items with no name
            }

            if (!Items.TryAdd(item.Name, item))
            {
                _logger.LogWarning($"Duplicate item name detected: {item.Name}");
            }
        }

        if (Items.Count == 0)
        {
            _logger.LogCritical("No items were loaded. Please check the source data.");
            throw new InvalidOperationException("No items were loaded. Please check the source data.");
        }
    }

    public Item? GetItemFromId(string id)
    {
        _logger.LogInformation($"Searching for item with ID: {id}");
        return Items.Values.FirstOrDefault(i => i.Id == id);
    }

    public Item? GetItemFromSlug(string slug)
    {
        _logger.LogInformation($"Searching for item with slug: {slug}");
        return Items.Values.FirstOrDefault(i => i.Slug == slug);
    }

    public Item? GetItemFromName(string name)
    {
        _logger.LogInformation($"Searching for item with name: {name}");
        return Items.Values.FirstOrDefault(i => i.Name == name);
    }
}
