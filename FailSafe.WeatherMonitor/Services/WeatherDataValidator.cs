using System.Globalization;
using FailSafe.WeatherMonitor.Models;

namespace FailSafe.WeatherMonitor.Services;

public class WeatherDataValidator
{
    public bool TryParse(
        string rawLine,
        out WeatherDataPoint measurement,
        out string error)
    {
        measurement = new WeatherDataPoint();
        error = string.Empty;

        string[] fields = rawLine.Split('\t');

        if (fields.Length != 4)
        {
            error = "Raden måste innehålla fyra fält.";
            return false;
        }

        string stationName = fields[0].Trim();

        if (string.IsNullOrWhiteSpace(stationName) ||
            stationName.Length > 100)
        {
            error = "Stationsnamnet saknas eller är för långt.";
            return false;
        }

        if (!DateTime.TryParseExact(
                fields[1].Trim(),
                "yyyy-MM-dd HH:mm:ss",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime timestamp))
        {
            error = "Ogiltigt datum eller klockslag.";
            return false;
        }

        if (!TryParseDecimal(fields[2], out decimal temperature) ||
            temperature < -100m || temperature > 60m)
        {
            error = "Ogiltig temperatur. Tillåtet intervall är -100 till 60 °C.";
            return false;
        }

        if (!TryParseDecimal(fields[3], out decimal humidity) ||
            humidity < 0m || humidity > 100m)
        {
            error = "Ogiltig luftfuktighet. Tillåtet intervall är 0–100 %.";
            return false;
        }

        measurement = new WeatherDataPoint
        {
            StationName = stationName,
            Timestamp = timestamp,
            Temperature = temperature,
            Humidity = humidity,
            DataSource = "CSV-File"
        };

        return true;
    }

    private static bool TryParseDecimal(string text, out decimal value)
    {
        string normalized = text.Trim();

        return decimal.TryParse(
            normalized,
            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out value);
    }
}