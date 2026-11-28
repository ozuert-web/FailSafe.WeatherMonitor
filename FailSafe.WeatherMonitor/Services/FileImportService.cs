using FailSafe.WeatherMonitor.Models;

namespace FailSafe.WeatherMonitor.Services;

public class FileImportService
{
    public async Task<string[]> ReadDataRowsAsync(string filePath)
    {
        string[] lines = await File.ReadAllLinesAsync(filePath);

        if (lines.Length == 0)
        {
            throw new InvalidDataException("Datafilen är tom.");
        }

        return lines.Skip(1).ToArray();
    }

    public async Task<(List<WeatherDataPoint> Valid, int Rejected)>
        ReadAndValidateAsync(string filePath, string logPath)
    {
        string[] rows = await ReadDataRowsAsync(filePath);

        var validator = new WeatherDataValidator();
        var validMeasurements = new List<WeatherDataPoint>();
        int rejected = 0;

        await using var log = new StreamWriter(logPath, append: false);

        foreach (string rawLine in rows)
        {
            if (validator.TryParse(rawLine, out var measurement, out _))
            {
                validMeasurements.Add(measurement);
            }
            else
            {
                await log.WriteLineAsync(rawLine);
                rejected++;
            }
        }

        return (validMeasurements, rejected);
    }
}