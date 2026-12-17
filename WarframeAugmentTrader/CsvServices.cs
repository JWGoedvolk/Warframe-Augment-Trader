using CsvHelper;
using WarframeAugmentTrader.Models;
using Microsoft.Extensions.Logging;

namespace WarframeAugmentTrader.Services;

public class CsvServices
{
    private readonly ILogger _logger;
    private const string SearchFile = "Searches.csv"; // Path to the file with all the items to search for
    private static string SearchFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), SearchFile);
    private ItemManager _itemManager;
    public List<Item> SearchItems;

    public CsvServices(ItemManager itemManager, ILogger logger)
    {
        _itemManager = itemManager;
        _logger = logger;
        SearchItems = new List<Item>();
        
        _logger.LogInformation("Reading and parsing search items...");

        if (!File.Exists(SearchFilePath))
        {
            _logger.LogError($"Search file not found at {SearchFilePath}");
            return;
        }

        using var reader = CsvReader.FromFile(SearchFilePath);
        var searchName = reader.GetFieldIndex("Name");
        while (reader.Read())
        {
            string name = reader.GetString(searchName);
            SearchItems.Add(_itemManager.Items[name]);
            _logger.LogInformation($"Search for: {name}");
        }
        _logger.LogInformation("Reading and parsing search items complete!");
    }
}
