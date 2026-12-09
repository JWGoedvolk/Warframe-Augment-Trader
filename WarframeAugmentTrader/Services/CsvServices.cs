using CsvHelper;
using WarframeAugmentTrader.Models;

namespace WarframeAugmentTrader.Services;

public class CsvServices
{
    private const string SearchFile = "Searches.csv"; // Path to the file with all the items to search for
    private static string SearchFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), SearchFile);
    private ItemManager _itemManager;
    public List<Item> SearchItems;

    public CsvServices(ItemManager itemManager)
    {
        _itemManager = itemManager;
        SearchItems = new List<Item>();
        
        Console.WriteLine("Reading and parsing search items...");

        if (!File.Exists(SearchFilePath))
        {
            Console.WriteLine($"Search file not found at {SearchFilePath}");
            return;
        }

        using var reader = CsvReader.FromFile(SearchFilePath);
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
