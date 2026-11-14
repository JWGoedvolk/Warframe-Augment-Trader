namespace WarframeAugmentTrader.Models;

public class ApiResponse<T>
{
    // ReSharper disable once PropertyCanBeMadeInitOnly.Global
    public T Data { get; set; }
}
