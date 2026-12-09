using System.Text.Json;
using CsvHelper;
using WarframeAugmentTrader.Models;

namespace WarframeAugmentTrader.Services;

/// <summary>
/// Manages item caching and lookups
/// </summary>
public class ItemManager
{
    
    private static string ItemFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "items.json"); // Path to the item file
    
    public Dictionary<string, Item> Items { get; set; } // A dictionary of the item name to its Item class
    
    /// <summary>
    /// Initialize the Item Manager and gather all items from the item file into its dictionary entry
    /// </summary>
    public ItemManager()
    {
        Console.WriteLine($"Starting the ItemManager constructor");
        
        Items = new Dictionary<string, Item>();
        
        Console.WriteLine("Reading and parsing items from file...");

        // Null check the search items file
        if (!File.Exists(ItemFile))
        {
            Console.WriteLine($"Item file not found at {ItemFile}");
            return;
        }
        else
        {
            string jsonString = File.ReadAllText(ItemFile); // get the content of the file as a string
            using JsonDocument document = JsonDocument.Parse(jsonString); // turn the string into a Json document
            JsonElement items = document.RootElement.GetProperty("data"); // get the property all the items are in

            // Loop through all the items in the Json document
            foreach (var item in items.EnumerateArray())
            {
                // Make a temporary item class to build from the current item from the file
                Item newItem = new Item(
                    item.GetProperty("id").GetString(),
                    item.GetProperty("i18n").GetProperty("en").GetProperty("name").GetString(),
                    item.GetProperty("slug").GetString(),
                    new List<string?>()
                    );
                foreach (var tag in item.GetProperty("tags").EnumerateArray())
                {
                    newItem.Tags?.Add(tag.GetString());
                }

                // Add the finished item from the file to the dictionary
                Items.Add(newItem.Name, newItem);
            }
            Console.WriteLine($"Item file reading and parsing complete!");

            Console.WriteLine($"Finished the ItemManager constructor");
        }
        
    }

    public Item? GetItemFromId(string id)
    {
        return Items.Values.FirstOrDefault(i => i.Id == id);
    }

    public Item? GetItemFromSlug(string slug)
    {
        return Items.Values.FirstOrDefault(i => i.Slug == slug);
    }

    public Item? GetItemFromName(string name)
    {
        return Items.Values.FirstOrDefault(i => i.Name == name);
    }
}
