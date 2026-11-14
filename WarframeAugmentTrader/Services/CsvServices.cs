using CsvHelper;
using WarframeAugmentTrader.Models;

namespace WarframeAugmentTrader.Services;

public class CsvServices
{
    private const string SearchFile = "C:\\Users\\User\\Repos\\WarframeAugmentTrader\\WarframeAugmentTrader\\WarframeAugmentTrader\\Searches.csv"; // Path to the file with all the items to search for
    private ItemManager _itemManager;
    public List<Item> SearchItems;

    public CsvServices(ItemManager itemManager)
    {
        _itemManager = itemManager;
        SearchItems = new List<Item>();
        
        Console.WriteLine("Reading and parsing search items...");
        using var reader = CsvReader.FromFile(SearchFile);
        var searchName = reader.GetFieldIndex("Name");
        while (reader.Read())
        {
            string name = reader.GetString(searchName);
            SearchItems.Add(_itemManager.Items[name]);
            Console.WriteLine($"search for: {name}");
        }
        Console.WriteLine($"Reading and parsing search items complete!");
    }
}
