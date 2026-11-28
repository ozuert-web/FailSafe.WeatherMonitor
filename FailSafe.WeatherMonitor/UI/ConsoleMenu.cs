using System.Globalization;
using System.Text.Json;
using FailSafe.WeatherMonitor.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Spectre.Console;

namespace FailSafe.WeatherMonitor.UI;

public class ConsoleMenu
{
    private readonly WeatherDataService _weatherService;
    private readonly FileImportService _importService;
    private readonly WeatherApiService _apiService;

    public ConsoleMenu(
        WeatherDataService weatherService,
        FileImportService importService,
        WeatherApiService apiService)
    {
        _weatherService = weatherService;
        _importService = importService;
        _apiService = apiService;
    }

    public async Task RunAsync()
    {
        while (true)
        {
            string choice = ShowMainMenu();

            if (choice == "Avsluta")
            {
                AnsiConsole.MarkupLine("[cyan]Programmet avslutas.[/]");
                return;
            }

            AnsiConsole.Clear();

            try
            {
                switch (choice)
                {
                    case "Importera historisk data från fil":
                        await ImportFileAsync();
                        break;

                    case "Hämta väderdata från API":
                        await FetchWeatherAsync();
                        break;

                    case "Visa väderstatistik":
                        await ShowStatisticsAsync();
                        break;
                }
            }
            catch (HttpRequestException)
            {
                ShowError("Kunde inte kontakta vädertjänsten. Kontrollera internet.");
            }
            catch (TaskCanceledException)
            {
                ShowError("Vädertjänsten svarade inte inom tidsgränsen.");
            }
            catch (JsonException)
            {
                ShowError("Vädertjänstens JSON-svar kunde inte läsas.");
            }
            catch (IOException ex)
            {
                ShowError(ex.Message);
            }
            catch (UnauthorizedAccessException)
            {
                ShowError("Åtkomst till filen eller loggfilen nekades.");
            }
            catch (DbUpdateException)
            {
                ShowError(
                    "Databassparningen misslyckades. " +
                    "Vissa tidigare mätningar kan redan ha sparats.");
            }
            catch (SqlException)
            {
                ShowError("Databasanropet misslyckades. Kontrollera anslutningen.");
            }
            catch (InvalidOperationException ex)
            {
                ShowError(ex.Message);
            }

            WaitForContinue();
        }
    }

    private string ShowMainMenu()
    {
        AnsiConsole.Clear();

        AnsiConsole.Write(
            new FigletText("TALHA")
                .Color(Color.Red));

        AnsiConsole.Write(
            new Panel(
                "[bold red]FailSafe WeatherMonitor[/]\n" +
                "[grey]Väderdata och statistik för drifttekniker[/]")
                .Border(BoxBorder.Rounded)
                .BorderStyle(new Style(Color.Red)));

        AnsiConsole.WriteLine();

        return AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("[bold]Vad vill du göra?[/]")
                .HighlightStyle(new Style(Color.Red))
                .AddChoices(
                    "Importera historisk data från fil",
                    "Hämta väderdata från API",
                    "Visa väderstatistik",
                    "Avsluta"));
    }


    private async Task ImportFileAsync()
    {
        AnsiConsole.MarkupLine("[bold cyan]Importera historisk data[/]");

        string filePath = Path.Combine(
            AppContext.BaseDirectory,
            "ImportedFiles",
            "weather_data.csv");

        string logPath = Path.Combine(
            AppContext.BaseDirectory,
            "bad_data.log");

        var result = await _importService.ReadAndValidateAsync(
            filePath, logPath);

        int imported = 0;
        int duplicates = 0;

        foreach (var measurement in result.Valid)
        {
            if (await _weatherService.SaveAsync(measurement))
            {
                imported++;
            }
            else
            {
                duplicates++;
            }
        }

        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Resultat")
            .AddColumn(new TableColumn("Antal rader").RightAligned());

        table.AddRow(
            "Totalt lästa",
            (result.Valid.Count + result.Rejected).ToString());

        table.AddRow("[green]Importerade[/]", imported.ToString());
        table.AddRow("[yellow]Dubbletter[/]", duplicates.ToString());
        table.AddRow("[red]Förkastade[/]", result.Rejected.ToString());

        AnsiConsole.Write(table);
        AnsiConsole.Write(new Text($"Loggfil: {logPath}\n"));
    }

    private async Task FetchWeatherAsync()
    {
        AnsiConsole.MarkupLine("[bold cyan]Aktuellt väder från Open-Meteo[/]");

        var measurement = await _apiService.GetCurrentWeatherAsync();
        bool saved = await _weatherService.SaveAsync(measurement);

        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Uppgift")
            .AddColumn("Värde");

        table.AddRow("Station", Markup.Escape(measurement.StationName));
        table.AddRow("Tid (UTC)", measurement.Timestamp.ToString("yyyy-MM-dd HH:mm"));
        table.AddRow("Temperatur", $"{Format(measurement.Temperature)} °C");
        table.AddRow("Luftfuktighet", $"{Format(measurement.Humidity)} %");
        table.AddRow("Datakälla", Markup.Escape(measurement.DataSource));

        AnsiConsole.Write(table);

        AnsiConsole.MarkupLine(saved
            ? "[green]Mätningen sparades i databasen.[/]"
            : "[yellow]Mätningen finns redan och sparades inte igen.[/]");
    }

    private async Task ShowStatisticsAsync()
    {
        var stations = await _weatherService.GetStationNamesAsync();

        if (stations.Count == 0)
        {
            AnsiConsole.MarkupLine(
                "[yellow]Databasen är tom. Importera eller hämta data först.[/]");
            return;
        }

        string station = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("[bold cyan]Välj mätstation[/]")
                .HighlightStyle(new Style(Color.Cyan))
                .UseConverter(name => Markup.Escape(name))
                .AddChoices(stations));

        var measurements = await _weatherService.GetMeasurementsAsync(station);

        if (measurements.Count == 0)
        {
            AnsiConsole.MarkupLine(
                "[yellow]Stationen saknar mätningar.[/]");
            return;
        }

        AnsiConsole.Clear();
        AnsiConsole.Write(new Text($"Station: {station}\n\n"));

        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Tid")
            .AddColumn(new TableColumn("Temperatur (°C)").RightAligned())
            .AddColumn(new TableColumn("Luftfuktighet (%)").RightAligned())
            .AddColumn("Datakälla");

        foreach (var measurement in measurements)
        {
            string time = measurement.Timestamp.ToString("yyyy-MM-dd HH:mm:ss");

            if (measurement.DataSource == "API")
            {
                time += " UTC";
            }

            table.AddRow(
                time,
                Format(measurement.Temperature),
                Format(measurement.Humidity),
                Markup.Escape(measurement.DataSource));
        }

        AnsiConsole.Write(table);

        var statistics = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Statistik")
            .AddColumn(new TableColumn("Värde").RightAligned());

        statistics.AddRow("Antal mätningar", measurements.Count.ToString());
        statistics.AddRow(
            "Lägsta temperatur",
            $"{Format(measurements.Min(x => x.Temperature))} °C");
        statistics.AddRow(
            "Högsta temperatur",
            $"{Format(measurements.Max(x => x.Temperature))} °C");
        statistics.AddRow(
            "Medeltemperatur",
            $"{Format(measurements.Average(x => x.Temperature))} °C");

        AnsiConsole.Write(statistics);
        AnsiConsole.MarkupLine(
            "[grey]API-tider visas i UTC. Filtider visas som de står i filen.[/]");
    }

    private static string Format(decimal value)
    {
        return value.ToString(
            "0.###",
            CultureInfo.GetCultureInfo("sv-SE"));
    }

    private static void ShowError(string message)
    {
        AnsiConsole.MarkupLine(
            $"[red]Fel: {Markup.Escape(message)}[/]");
    }

    private static void WaitForContinue()
    {
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine(
            "[grey]Tryck på valfri tangent för att återgå till menyn.[/]");

        Console.ReadKey(intercept: true);
    }
}
