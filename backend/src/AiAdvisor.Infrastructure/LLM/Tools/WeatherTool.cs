using System.Text.Json;
using System.Text.Json.Serialization;

namespace AiAdvisor.Infrastructure.LLM.Tools;

public sealed class WeatherTool(HttpClient http)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<string> GetWeatherAsync(string location, CancellationToken ct = default)
    {
        // ── 1. Geocode city name → lat/lon ────────────────────────────────────
        var geoUrl = "https://geocoding-api.open-meteo.com/v1/search" +
                     $"?name={Uri.EscapeDataString(location)}&count=1&language=en&format=json";


        var geoResponse = await http.GetAsync(geoUrl, ct);
        if (!geoResponse.IsSuccessStatusCode)
            return $"Could not look up location '{location}'.";

        var geoJson = await geoResponse.Content.ReadAsStringAsync(ct);
        var geo = JsonSerializer.Deserialize<GeocodingResponse>(geoJson, JsonOptions);

        if (geo?.Results is not { Length: > 0 })
            return $"Location not found: '{location}'.";

        var place = geo.Results[0];

        // ── 2. Fetch current weather for those coordinates ────────────────────
        var weatherUrl = "https://api.open-meteo.com/v1/forecast" +
                         $"?latitude={place.Latitude}&longitude={place.Longitude}" +
                         "&current=temperature_2m,relative_humidity_2m,weather_code,wind_speed_10m" +
                         "&timezone=auto";

        var weatherResponse = await http.GetAsync(weatherUrl, ct);
        if (!weatherResponse.IsSuccessStatusCode)
            return $"Could not fetch weather for {place.Name}.";

        var weatherJson = await weatherResponse.Content.ReadAsStringAsync(ct);
        var weather = JsonSerializer.Deserialize<WeatherResponse>(weatherJson, JsonOptions);

        if (weather?.Current is null)
            return $"No weather data available for {place.Name}.";

        var c = weather.Current;
        var description = DescribeCode(c.WeatherCode);

        return $"{place.Name}, {place.Country}: {c.Temperature:F0}°C, {description}. " +
               $"Humidity {c.RelativeHumidity}%, wind {c.WindSpeed:F0} km/h.";
    }

    // WMO weather interpretation codes → readable description
    private static string DescribeCode(int code) => code switch
    {
        0         => "clear sky",
        1         => "mainly clear",
        2         => "partly cloudy",
        3         => "overcast",
        45 or 48  => "foggy",
        51 or 53 or 55 => "drizzle",
        61 or 63 or 65 => "rain",
        71 or 73 or 75 => "snow",
        80 or 81 or 82 => "showers",
        95        => "thunderstorm",
        96 or 99  => "thunderstorm with hail",
        _         => "conditions unknown",
    };

    // ── JSON response shapes ──────────────────────────────────────────────────

    private sealed record GeocodingResponse(
        [property: JsonPropertyName("results")] GeocodingResult[]? Results);

    private sealed record GeocodingResult(
        [property: JsonPropertyName("name")]      string Name,
        [property: JsonPropertyName("country")]   string Country,
        [property: JsonPropertyName("latitude")]  double Latitude,
        [property: JsonPropertyName("longitude")] double Longitude);

    private sealed record WeatherResponse(
        [property: JsonPropertyName("current")] CurrentWeather? Current);

    private sealed record CurrentWeather(
        [property: JsonPropertyName("temperature_2m")]        double Temperature,
        [property: JsonPropertyName("relative_humidity_2m")]  int    RelativeHumidity,
        [property: JsonPropertyName("weather_code")]          int    WeatherCode,
        [property: JsonPropertyName("wind_speed_10m")]        double WindSpeed);
}
