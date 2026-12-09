using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using WarframeAugmentTrader.Services;
using WarframeAugmentTrader.Models;
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.

namespace WarframeAugmentTrader.API;

/// <summary>
/// Communicates with the warframe.market API
/// </summary>
public class WarframeMarketClient
{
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
    public WarframeMarketClient(ItemManager itemManager)
    {
        _http = new HttpClient();
        _http.BaseAddress = new Uri(BaseUrl);
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("FactionAugmentTracker/1.0");
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        
        _itemManager = itemManager;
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
            Console.WriteLine($"Rate limited. Retrying in {retryDelay.TotalMilliseconds:F1}s..");
            await Task.Delay(retryDelay);
        }
        
        throw new InvalidOperationException("Unexpected retry loop exit.");
    }

    public async Task<List<TopOrders>> GetTopOrdersFromSearchFile(List<Item> items)
    {
        if (items.Count == 0)
        {
            Console.WriteLine("No items found");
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

            Console.WriteLine($"Requested URL: {response.RequestMessage?.RequestUri}");
            Console.WriteLine($"Status: {(int)response.StatusCode}");
            Console.WriteLine($"Response: {error}");
            return new TopOrders();
        }
        
        var json = await response.Content.ReadAsStringAsync();
        
        var result = JsonSerializer.Deserialize<ApiResponse<TopOrders>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (result?.Data == null)
        {
            Console.WriteLine($"Failed to deserialize response for {searchTerm}. Response: {json}");
            Console.WriteLine($"Requested URL: {response.RequestMessage?.RequestUri}");
            Console.WriteLine($"Status: {(int)response.StatusCode}");
            Console.WriteLine($"Response: {json}");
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
}
