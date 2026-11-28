using FailSafe.WeatherMonitor.Data;
using FailSafe.WeatherMonitor.Models;
using Microsoft.EntityFrameworkCore;

namespace FailSafe.WeatherMonitor.Services;

public class WeatherDataService
{
    private readonly WeatherDbContext _context;

    public WeatherDataService(WeatherDbContext context)
    {
        _context = context;
    }

    public async Task<bool> SaveAsync(WeatherDataPoint measurement)
    {
        bool alreadyExists = await _context.WeatherDataPoints
            .AnyAsync(x =>
                x.StationName == measurement.StationName &&
                x.Timestamp == measurement.Timestamp);

        if (alreadyExists)
        {
            return false;
        }

        await _context.WeatherDataPoints.AddAsync(measurement);
        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<List<string>> GetStationNamesAsync()
    {
        return await _context.WeatherDataPoints
            .AsNoTracking()
            .Select(x => x.StationName)
            .Distinct()
            .OrderBy(name => name)
            .ToListAsync();
    }

    public async Task<List<WeatherDataPoint>> GetMeasurementsAsync(
        string stationName)
    {
        return await _context.WeatherDataPoints
            .AsNoTracking()
            .Where(x => x.StationName == stationName)
            .OrderBy(x => x.Timestamp)
            .ThenBy(x => x.Id)
            .ToListAsync();
    }
}
