using FailSafe.WeatherMonitor.Data;
using FailSafe.WeatherMonitor.Services;
using FailSafe.WeatherMonitor.UI;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Spectre.Console;

try
{
    var configuration = new ConfigurationBuilder()
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.json", optional: false)
        .Build();

    var connectionString =
        configuration.GetConnectionString("WeatherDatabase")
        ?? throw new InvalidOperationException(
            "Anslutningssträngen WeatherDatabase saknas.");

    var options = new DbContextOptionsBuilder<WeatherDbContext>()
        .UseSqlServer(connectionString)
        .Options;

    await using var context = new WeatherDbContext(options);

    var weatherService = new WeatherDataService(context);
    var importService = new FileImportService();
    var apiService = new WeatherApiService();

    var menu = new ConsoleMenu(
        weatherService,
        importService,
        apiService);

    await menu.RunAsync();
}
catch (Exception ex) when (
    ex is IOException ||
    ex is UnauthorizedAccessException ||
    ex is InvalidOperationException ||
    ex is FormatException)
{
    AnsiConsole.MarkupLine(
        $"[red]Kunde inte starta programmet: {Markup.Escape(ex.Message)}[/]");
}
