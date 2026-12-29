using System.Text;
using System.Text.Json;
using Poe2Market;

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = new UTF8Encoding(false);
var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
object result;
using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(40));
try
{
    using var request = JsonDocument.Parse(await Console.In.ReadToEndAsync(timeout.Token));
    var data = request.RootElement;
    string? Read(string key) => data.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String
        ? value.GetString() : null;

    Market? rates = null;
    if (args.Length == 1)
    {
        try { rates = Market.Read(args[0]); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or KeyNotFoundException or InvalidOperationException or FormatException) { }
    }
    result = await ItemPrice.Price(Read("item_text"), Read("league")?.Trim() ?? rates?.League ?? "", rates, timeout.Token);
}
catch (OperationCanceledException)
{
    result = new { status = "timeout", message = "Trade did not respond in time." };
}
catch (Exception error) when (error is HttpRequestException or IOException or InvalidOperationException or JsonException or KeyNotFoundException)
{
    var message = error is InvalidOperationException ? error.Message : "Trade search unavailable. Try again.";
    result = new { status = "error", message };
}
Console.WriteLine(JsonSerializer.Serialize(new { result, retry_after_seconds = Pricing.RetryAfterSeconds }, options));
