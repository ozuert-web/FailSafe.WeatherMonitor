using System.Text.Json.Serialization;

namespace FailSafe.WeatherMonitor.Models;

public class OpenMeteoResponse
{
    [JsonPropertyName("current")]
    public OpenMeteoCurrent? Current { get; set; }
}

public class OpenMeteoCurrent
{
    [JsonPropertyName("time")]
    public string? Time { get; set; }

    [JsonPropertyName("temperature_2m")]
    public decimal? Temperature { get; set; }

    [JsonPropertyName("relative_humidity_2m")]
    public decimal? Humidity { get; set; }
}