using FailSafe.WeatherMonitor.Models;
using Microsoft.EntityFrameworkCore;

namespace FailSafe.WeatherMonitor.Data;

public class WeatherDbContext : DbContext
{
    public WeatherDbContext(DbContextOptions<WeatherDbContext> options)
        : base(options)
    {
    }

    public DbSet<WeatherDataPoint> WeatherDataPoints =>
        Set<WeatherDataPoint>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var entity = modelBuilder.Entity<WeatherDataPoint>();

        entity.HasKey(x => x.Id);

        entity.Property(x => x.StationName)
            .IsRequired()
            .HasMaxLength(100);

        entity.Property(x => x.Timestamp)
            .IsRequired();

        entity.Property(x => x.Temperature)
            .HasPrecision(6,3);
        entity.Property(x => x.Humidity)
            .HasPrecision(5, 2);
        entity.Property(x => x.DataSource)
            .IsRequired()
            .HasMaxLength(20);

        entity.HasIndex(x => new { x.StationName, x.Timestamp })
            .IsUnique();
    }
}