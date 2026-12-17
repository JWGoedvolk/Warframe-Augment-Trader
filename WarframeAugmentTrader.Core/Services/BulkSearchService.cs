using CsvHelper;
using Microsoft.Extensions.Logging;
using System.Globalization;
using WarframeAugmentTrader.API;
using WarframeAugmentTrader.Models;
using WarframeAugmentTrader.Services;

namespace WarframeAugmentTrader.Core.Services;

public sealed record BulkSearchOutcome(
    int NamesRead,
    int ItemsMatched,
    IReadOnlyList<string> UnknownNames,
    IReadOnlyList<TopOrders> Results);

public sealed class BulkSearchService
{
    private const int MaxNames = 100;
    private readonly ItemManager _itemManager;
    private readonly WarframeMarketClient _market;
    private readonly ILogger<BulkSearchService> _logger;

    public BulkSearchService(
        ItemManager itemManager,
        WarframeMarketClient market,
        ILogger<BulkSearchService> logger)
    {
        _itemManager = itemManager;
        _market = market;
        _logger = logger;
    }

    public async Task<BulkSearchOutcome> SearchCsvAsync(Stream csvStream)
    {
        using var textReader = new StreamReader(csvStream);
        using var csv = CsvReader.Create(textReader);

        if (!await csv.ReadAsync())
        {
            throw new InvalidDataException("CSV file is empty.");
        }

        var nameCollumnIndex = csv.GetFieldIndex("Name");
        if (nameCollumnIndex < 0)
        {
            throw new InvalidDataException("CSV file must contain a 'Name' column.");
        }
        List<string> names = new();

        while (await csv.ReadAsync())
        {
            var name = csv.GetString(nameCollumnIndex)?.Trim();
            if (!string.IsNullOrWhiteSpace(name))
            {
                names.Add(name);
            }

            // Current searches call Warframe Market one item at a time.
            // Cap this first version to keep a single upload request bounded.
            if (names.Count > MaxNames)
            {
                throw new InvalidDataException(
                    $"A CSV can contain at most {MaxNames} item names.");
            }
        }

        if (names.Count == 0)
        {
            throw new InvalidDataException("CSV file contains no item names.");
        }

        var matchedItems = new List<Item>();
        var unknownNames = new List<string>();

        foreach (var name in names)
        {
            if (_itemManager.Items.TryGetValue(name, out var item))
            {
                matchedItems.Add(item);

            }
            else
            {
                unknownNames.Add(name);
            }
        }

        _logger.LogInformation(
            "Bulk search parsed {NamesRead} names and matched {ItemsMatched} items",
            names.Count,
            matchedItems.Count);

        var results = await _market.GetTopOrdersFromSearchFile(matchedItems);
        return new BulkSearchOutcome(
            names.Count,
            matchedItems.Count,
            unknownNames,
            results);
    }
}