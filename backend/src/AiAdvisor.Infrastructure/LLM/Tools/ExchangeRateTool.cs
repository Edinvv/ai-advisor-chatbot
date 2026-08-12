using System.Text.Json;
using System.Text.Json.Serialization;

namespace AiAdvisor.Infrastructure.LLM.Tools;

public sealed class ExchangeRateTool(HttpClient http)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<string> GetExchangeRateAsync(
        string from, string to, double amount = 1, CancellationToken ct = default)
    {
        var fromUpper = from.ToUpperInvariant();
        var toUpper   = to.ToUpperInvariant();

        var url = $"https://api.frankfurter.app/latest" +
                  $"?amount={amount}&from={fromUpper}&to={toUpper}";

        var response = await http.GetAsync(url, ct);
        if (!response.IsSuccessStatusCode)
            return $"Could not fetch exchange rate for {fromUpper} → {toUpper}.";

        var json = await response.Content.ReadAsStringAsync(ct);
        var result = JsonSerializer.Deserialize<ExchangeRateResponse>(json, JsonOptions);

        if (result?.Rates is null || !result.Rates.TryGetValue(toUpper, out var converted))
            return $"Exchange rate not available for {fromUpper} → {toUpper}.";

        return $"{amount} {fromUpper} = {converted:F2} {toUpper} (rate as of {result.Date}).";
    }

    private sealed record ExchangeRateResponse(
        [property: JsonPropertyName("amount")] double Amount,
        [property: JsonPropertyName("base")]   string Base,
        [property: JsonPropertyName("date")]   string Date,
        [property: JsonPropertyName("rates")]  Dictionary<string, double>? Rates);
}
