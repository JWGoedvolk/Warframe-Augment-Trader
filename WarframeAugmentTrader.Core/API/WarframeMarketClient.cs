using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using WarframeAugmentTrader.Services;
using WarframeAugmentTrader.Models;
using Microsoft.Extensions.Logging;
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.

namespace WarframeAugmentTrader.API;

/// <summary>
/// Communicates with the warframe.market API
/// </summary>
public class WarframeMarketClient
{
    private readonly ILogger<WarframeMarketClient> _logger;

    private const string BaseUrl = "https://api.warframe.market/v2/";
    private readonly HttpClient _http;
    ItemManager _itemManager;
    private readonly SemaphoreSlim _requestLock = new(1, 1);
    private DateTimeOffset _lastSearchTime = DateTimeOffset.MinValue;
    private static readonly TimeSpan RequestInterval = TimeSpan.FromMilliseconds(400);
    private const int MaxEntries = 3;
    

    /// <summary>
    /// Creates an HTTP client for sending and receiving API requests. Also initializes the item database from the item file
    /// </summary>
    public WarframeMarketClient(ItemManager itemManager, ILogger<WarframeMarketClient> logger)
    {
        _logger = logger;
        _logger.LogInformation("Initializing WarframeMarketClient...");

        _logger.LogInformation("Creating HTTP client for Warframe Market API...");
        _http = new HttpClient();
        _http.BaseAddress = new Uri(BaseUrl);
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("FactionAugmentTracker/1.0");
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        _logger.LogInformation("Succesfully created HTTP client for Warframe Market API...");


        _itemManager = itemManager;

        if (_itemManager is null)
        {
            _logger.LogCritical("Warframce Client was not provided with an ItemManager instance. This is required to store and retrieve item information.");
        }
    }

    public async Task<HttpResponseMessage> GetAsync(string endpoint)
    {
        for (int attempt = 0; attempt <= MaxEntries; attempt++)
        {
            HttpResponseMessage response;
            await _requestLock.WaitAsync();

            // Try to wait out the remaining time
            try
            {
                var elapsed = DateTimeOffset.Now - _lastSearchTime;
                var remaining = RequestInterval - elapsed;

                if (remaining > TimeSpan.Zero)
                {
                    await Task.Delay(remaining);
                }

                _lastSearchTime = DateTimeOffset.Now;

                response = await _http.GetAsync(endpoint);
            }
            finally
            {
                _requestLock.Release();
            }

            if (response.StatusCode != HttpStatusCode.TooManyRequests)
            {
                return response;
            }

            if (attempt == MaxEntries)
            {
                return response;
            }
            
            TimeSpan retryDelay = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(Math.Pow(2, attempt + 1));
            response.Dispose();
            _logger.LogInformation($"Rate limited. Retrying in {retryDelay.TotalMilliseconds:F1}s..");
            await Task.Delay(retryDelay);
        }
        
        _logger.LogCritical("Unexpected retry loop exit.");
        throw new InvalidOperationException("Unexpected retry loop exit.");
    }

    public async Task<List<TopOrders>> GetTopOrdersFromSearchFile(List<Item> items)
    {
        if (items.Count == 0)
        {
            _logger.LogInformation("No items found");
            return new List<TopOrders>();
        }

        List<TopOrders> topOrders = new List<TopOrders>();
        foreach (var item in items)
        {
            TopOrders topOrder = await GetTopOrdersForItem(item.Slug);
            topOrders.Add(topOrder);
        }

        return topOrders ?? new List<TopOrders>();
    }

    public async Task<TopOrders> GetTopOrdersForItem(string searchTerm, bool isSlug = true)
    {
        if (!isSlug)
        {
            searchTerm = _itemManager.Items[searchTerm].Slug;
        }
        
#pragma warning disable SYSLIB0013
        var response = await GetAsync($"orders/item/{Uri.EscapeUriString(searchTerm)}/top");
#pragma warning restore SYSLIB0013
        
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();

            _logger.LogInformation($"Requested URL: {response.RequestMessage?.RequestUri}");
            _logger.LogInformation($"Status: {(int)response.StatusCode}");
            _logger.LogInformation($"Response: {error}");
            return new TopOrders();
        }
        
        var json = await response.Content.ReadAsStringAsync();
        
        var result = JsonSerializer.Deserialize<ApiResponse<TopOrders>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (result?.Data == null)
        {
            _logger.LogInformation($"Failed to deserialize response for {searchTerm}. Response: {json}");
            _logger.LogInformation($"Requested URL: {response.RequestMessage?.RequestUri}");
            _logger.LogInformation($"Status: {(int)response.StatusCode}");
            return new TopOrders();
        }
        TopOrders orders = result.Data;
        if (isSlug)
        {
            orders.OrderedItem = _itemManager.GetItemFromSlug(searchTerm);
        }
        else
        {
            orders.OrderedItem = _itemManager.GetItemFromId(searchTerm);
        }
            return orders;
    }

    public async Task<List<Item>> AsyncGetItems()
    {
        using var response = await GetAsync("items"); // Get the item json from the API

        response.EnsureSuccessStatusCode();

        string json = await response.Content.ReadAsStringAsync(); // get the json string from the response

        var result = JsonSerializer.Deserialize<ApiResponse<List<MarketItemDto>>>(
        json,
        new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (result?.Data is null)
        {
            _logger.LogCritical("Warframe Market returned an empty or invalid item catalogue.");
            throw new InvalidOperationException("Warframe Market returned an empty or invalid item catalogue.");
        }

        // Convert the API DTOs into the application's existing Item model.
        // The API's default language is English, but use the slug as a fallback
        // in case a translated name is missing.
        var items = result.Data
            .Where(apiItem =>
                !string.IsNullOrWhiteSpace(apiItem.Id) &&
                !string.IsNullOrWhiteSpace(apiItem.Slug))
            .Select(apiItem =>
            {
                var englishName = apiItem.I18n?.GetValueOrDefault("en")?.Name;
                var name = string.IsNullOrWhiteSpace(englishName)
                    ? apiItem.Slug
                    : englishName;

                return new Item(
                    apiItem.Id,
                    name,
                    apiItem.Slug,
                    apiItem.Tags);
            })
            .ToList();

        if (items.Count == 0)
        {
            _logger.LogCritical("Warframe Market returned no usable items.");
            throw new InvalidOperationException("Warframe Market returned no usable items.");
        }

        return items;
    }

    // These small DTOs represent the JSON fields needed from /v2/items.
    // They are private because the rest of the app uses the Item model instead.
    private sealed class MarketItemDto
    {
        public string? Id { get; set; }
        public string? Slug { get; set; }
        public List<string?>? Tags { get; set; }
        public Dictionary<string, ItemLocalizationDto>? I18n { get; set; }
    }

    private sealed class ItemLocalizationDto
    {
        public string? Name { get; set; }
    }
}
