using System.Globalization;
using System.Text.Json;
using FailSafe.WeatherMonitor.Models;

namespace FailSafe.WeatherMonitor.Services;

public class WeatherApiService
{
    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromSeconds(20)
    };

    private const string ApiUrl =
        "https://api.open-meteo.com/v1/forecast" +
        "?latitude=57.6832" +
        "&longitude=11.9511" +
        "&current=temperature_2m,relative_humidity_2m" +
        "&timezone=GMT";

    public async Task<string> FetchJsonAsync()
    {
        using var response = await Client.GetAsync(ApiUrl);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsStringAsync();
    }

    public async Task<WeatherDataPoint> GetCurrentWeatherAsync()
    {
        string json = await FetchJsonAsync();

        var response = JsonSerializer.Deserialize<OpenMeteoResponse>(json);

        var current = response?.Current
            ?? throw new InvalidDataException(
                "API-svaret saknar aktuella väderdata.");

        if (!DateTime.TryParseExact(
                current.Time,
                new[] { "yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd'T'HH:mm:ss" },
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal |
                DateTimeStyles.AdjustToUniversal,
                out DateTime timestamp))
        {
            throw new InvalidDataException(
                "API-svaret innehåller en ogiltig tidstämpel.");
        }

        if (current.Temperature is not decimal temperature ||
            temperature < -100m || temperature > 60m)
        {
            throw new InvalidDataException(
                "API-svaret saknar en giltig temperatur.");
        }

        if (current.Humidity is not decimal humidity ||
            humidity < 0m || humidity > 100m)
        {
            throw new InvalidDataException(
                "API-svaret saknar en giltig luftfuktighet.");
        }

        return new WeatherDataPoint
        {
            StationName = "Goteborg_OpenMeteo",
            Timestamp = timestamp,
            Temperature = temperature,
            Humidity = humidity,
            DataSource = "API"
        };
    }
}