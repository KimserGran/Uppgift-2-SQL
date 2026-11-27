using System.Globalization;
using System.Text;
using FailSafeWeatherMonitor.Core.Models;
using FailSafeWeatherMonitor.Data;
using FailSafeWeatherMonitor.Data.Services;
using Microsoft.EntityFrameworkCore;
using Spectre.Console;
using Spectre.Console.Rendering;

Console.OutputEncoding = Encoding.UTF8;
StartupAnimation.Run();

return new WeatherDashboard().Run();

sealed class WeatherDashboard
{
    private const int HistoryLimit = 12;

    private const string Accent = "#46d9ff";
    private const string Purple = "#b49cff";
    private const string Green = "#5ce1a3";
    private const string Muted = "#91a6bd";
    private const string Warning = "#ffc46b";

    private static readonly CultureInfo Swedish =
        CultureInfo.GetCultureInfo("sv-SE");

    private static readonly string[] Menu =
    [
        "Byt väderstation",
        "Visa mäthistorik och statistik",
        "Uppdatera från databasen",
        "Importera CSV",
        "Hämta live-data från API",
        "Visa importlogg",
        "Avsluta"
    ];

    private readonly bool interactive =
        !Console.IsInputRedirected && !Console.IsOutputRedirected;

    private DashboardData? data;
    private string? selectedStation;
    private string? databaseError;

    public int Run()
    {
        try
        {
            using var db = new WeatherDbContextFactory()
                .CreateDbContext([]);

            db.Database.Migrate();
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine(
                "[red bold]Database initialization failed.[/]");

            AnsiConsole.MarkupLine(
                $"[red]{Safe(ex.GetBaseException().Message)}[/]");

            if (interactive)
            {
                Pause();
            }

            return 1;
        }

        Refresh();

        if (!interactive)
        {
            RenderDashboard();
            return databaseError is null ? 0 : 1;
        }

        while (true)
        {
            AnsiConsole.Clear();
            RenderDashboard();
            AnsiConsole.WriteLine();

            string action = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title(
                        $"[{Accent} bold]KONTROLLPANEL[/] " +
                        $"[{Muted}]↑ ↓ välj · Enter öppnar[/]")
                    .HighlightStyle(
                        new Style(
                            Color.Aqua,
                            decoration: Decoration.Bold))
                    .AddChoices(Menu));

            switch (action)
            {
                case "Byt väderstation":
                    SelectStation();
                    break;

                case "Visa mäthistorik och statistik":
                    ShowHistory();
                    break;

                case "Uppdatera från databasen":
                    Refresh();
                    break;

                case "Importera CSV":
                    ImportCsv();
                    break;

                case "Hämta live-data från API":
                    FetchLiveWeather();
                    break;

                case "Visa importlogg":
                    ShowImportLog();
                    break;

                case "Avsluta":
                    return 0;
            }
        }
    }

    private void Refresh()
    {
        databaseError = null;

        try
        {
            DashboardData Load()
            {
                using var db = new WeatherDbContextFactory()
                    .CreateDbContext([]);

                return ReadDashboard(
                    db.WeatherDataPoints.AsNoTracking());
            }

            data = interactive
                ? AnsiConsole.Status()
                    .Spinner(Spinner.Known.Dots)
                    .Start(
                        $"[{Accent}]Läser väderdata från SQL Server...[/]",
                        _ => Load())
                : Load();

            selectedStation = data.Station;
        }
        catch (Exception ex)
        {
            databaseError = ex.GetBaseException().Message;
        }
    }

    private DashboardData ReadDashboard(
        IQueryable<WeatherDataPoint> readings)
    {
        var stations = readings
            .Select(x => x.StationName)
            .Distinct()
            .OrderBy(x => x)
            .ToArray();

        string? station = selectedStation;

        if (station is null ||
            !stations.Contains(station, StringComparer.Ordinal))
        {
            station = readings
                .OrderByDescending(x => x.TimeStamp)
                .ThenByDescending(x => x.Id)
                .Select(x => x.StationName)
                .FirstOrDefault();
        }

        var history = station is null
            ? []
            : readings
                .Where(x => x.StationName == station)
                .OrderByDescending(x => x.TimeStamp)
                .ThenByDescending(x => x.Id)
                .ToArray();

        return new DashboardData(
            stations,
            station,
            readings.Count(),
            history);
    }

    private void RenderDashboard()
    {
        if (AnsiConsole.Profile.Width >= 72)
        {
            AnsiConsole.Write(
                new FigletText("FAILSAFE")
                    .Centered()
                    .Color(Color.Aqua));
        }
        else
        {
            AnsiConsole.Write(
                new Markup($"[{Accent} bold]FAILSAFE[/]")
                    .Centered());

            AnsiConsole.WriteLine();
        }

        string mode = databaseError is null
            ? $"[{Green}]● SQL SERVER[/]"
            : $"[{Warning}]● DATABASFEL[/]";

        AnsiConsole.Write(
            new Rule(
                $"[{Accent} bold]WEATHER MONITOR[/]  {mode}")
                .RuleStyle(Muted));

        if (databaseError is not null)
        {
            AnsiConsole.Write(
                Card(
                    "Databasfel",
                    $"[{Warning}]{Safe(databaseError)}[/]",
                    Warning));

            if (data is not null)
            {
                AnsiConsole.MarkupLine(
                    $"[{Warning}]Visar senaste lyckade hämtning för " +
                    $"{Safe(data.Station ?? "vald station")}.[/]");
            }
        }

        if (data?.History.FirstOrDefault() is not { } latest)
        {
            AnsiConsole.Write(
                Card(
                    "Mätdata",
                    databaseError is null
                        ? $"[{Muted}]Inga mätningar sparade. " +
                          "Importera CSV eller hämta live-data från API.[/]"
                        : $"[{Muted}]Välj Uppdatera från databasen " +
                          "för att försöka igen.[/]",
                    Muted));

            return;
        }

        AnsiConsole.MarkupLine(
            $"[{Accent} bold]{Safe(data.Station ?? "")}[/]  " +
            $"[{Muted}]· senaste mätning[/]  " +
            $"[white]{FormatTimestamp(latest.TimeStamp)}[/]  " +
            $"[{Muted}]· {Safe(latest.DataSource)}[/]");

        var metrics = new IRenderable[]
        {
            Card(
                "Temperatur",
                $"[{Accent} bold]{Number(latest.Temperature)} °C[/]",
                Accent),

            Card(
                "Luftfuktighet",
                $"[{Purple} bold]{Number(latest.Humidity)} %[/]",
                Purple),

            Card(
                "Mätningar totalt",
                $"[{Green} bold]{data.Total.ToString("N0", Swedish)}[/]  " +
                $"[{Muted}]· {data.Stations.Length} " +
                $"{(data.Stations.Length == 1 ? "station" : "stationer")}[/]",
                Green)
        };

        if (AnsiConsole.Profile.Width >= 80)
        {
            var grid = new Grid().Expand();

            foreach (var _ in metrics)
            {
                grid.AddColumn(new GridColumn
                {
                    Width =
                        (AnsiConsole.Profile.Width - 4) / metrics.Length
                });
            }

            grid.AddRow(metrics);

            AnsiConsole.Write(grid);
        }
        else
        {
            AnsiConsole.Write(new Rows(metrics));
        }

        AnsiConsole.Write(
            RenderTrend(data.History.Take(HistoryLimit).ToArray()));
    }

    private static Panel RenderTrend(WeatherDataPoint[] history)
    {
        var chronological = history.Reverse().ToArray();

        var temperatures = chronological
            .Select(x => x.Temperature)
            .ToArray();

        double min = temperatures.Min();
        double max = temperatures.Max();
        double span = max - min;

        const string bars = "▁▂▃▄▅▆▇█";

        string first = chronological[0].TimeStamp
            .ToString("d MMM HH:mm", Swedish);

        string last = chronological[^1].TimeStamp
            .ToString("d MMM HH:mm", Swedish);

        string period = chronological.Length == 1
            ? last
            : $"{first} → {last}";

        string chart;

        if (AnsiConsole.Profile.Width >= 64 &&
            temperatures.Length > 1 &&
            span > 0)
        {
            const int rows = 5;

            var heights = temperatures
                .Select(value =>
                    1 + (int)Math.Round(
                        (value - min) / span *
                        (rows * bars.Length - 1)))
                .ToArray();

            var lines = new List<string>();

            for (int row = rows - 1; row >= 0; row--)
            {
                var cells = heights.Select((height, index) =>
                {
                    int fill = Math.Clamp(
                        height - row * bars.Length,
                        0,
                        bars.Length);

                    string color = temperatures[index] < 0
                        ? Accent
                        : Purple;

                    return fill == 0
                        ? $"[{Muted}] ·  [/]"
                        : $"[{color}]{new string(bars[fill - 1], 3)}[/] ";
                });

                string tick = row == rows - 1
                    ? Number(max)
                    : row == 0
                        ? Number(min)
                        : "";

                lines.Add(
                    $"[{Muted}]{tick,6}  │[/] " +
                    $"{string.Concat(cells)}");
            }

            chart = string.Join("\n", lines) +
                $"\n[{Muted}]        └─ {period}[/]";
        }
        else
        {
            string sparkline = string.Concat(
                temperatures.Select(value =>
                {
                    int level = span == 0
                        ? 3
                        : (int)Math.Round(
                            (value - min) / span * (bars.Length - 1));

                    return
                        $"[{(value < 0 ? Accent : Purple)}]" +
                        $"{bars[level]}[/]";
                }));

            chart = $"{sparkline}  [{Muted}]{period}[/]";
        }

        return Card(
            $"Temperaturtrend · {history.Length} " +
            $"{(history.Length == 1 ? "mätning" : "mätningar")}",

            $"{chart}\n" +
            $"[{Muted}]Min[/] {Number(min)} °C   " +
            $"[{Muted}]Medel[/] {Number(temperatures.Average())} °C   " +
            $"[{Muted}]Max[/] {Number(max)} °C",

            Accent);
    }

    private void SelectStation()
    {
        if (data?.Stations is not { Length: > 0 } stations)
        {
            Pause("Inga väderstationer att välja.");
            return;
        }

        var options = stations
            .Select(name => new StationChoice(name))
            .ToList();

        var back = new StationChoice(null);

        options.Insert(0, back);

        var choice = AnsiConsole.Prompt(
            new SelectionPrompt<StationChoice>()
                .Title($"[{Accent} bold]VÄLJ VÄDERSTATION[/]")
                .PageSize(10)
                .HighlightStyle(
                    new Style(
                        Color.Aqua,
                        decoration: Decoration.Bold))
                .UseConverter(option =>
                    option.Name is null
                        ? "Tillbaka"
                        : Safe(option.Name))
                .AddChoices(options));

        if (choice.Name is { } station)
        {
            selectedStation = station;
            Refresh();
        }
    }

    private void ShowHistory()
    {
        if (data?.History is not { Length: > 0 } history)
        {
            Pause("Inga mätningar att visa.");
            return;
        }

        AnsiConsole.Clear();

        AnsiConsole.Write(
            new Rule($"[{Accent} bold]MÄTHISTORIK OCH STATISTIK[/]")
                .RuleStyle(Muted));

        AnsiConsole.MarkupLine(
            $"[{Accent}]{Safe(data.Station ?? "")}[/]  " +
            $"[{Muted}]· {history.Length} mätningar[/]");

        double minTemperature = history.Min(x => x.Temperature);
        double maxTemperature = history.Max(x => x.Temperature);
        double avgTemperature = history.Average(x => x.Temperature);

        var statistics = new Table()
            .RoundedBorder()
            .BorderColor(Color.Grey);

        statistics.AddColumn("Statistik");
        statistics.AddColumn("Värde");

        statistics.AddRow(
            "Lägsta temperatur",
            $"[{Accent}]{Number(minTemperature)} °C[/]");

        statistics.AddRow(
            "Högsta temperatur",
            $"[{Purple}]{Number(maxTemperature)} °C[/]");

        statistics.AddRow(
            "Genomsnittlig temperatur",
            $"[{Green}]{Number(avgTemperature)} °C[/]");

        statistics.AddRow(
            "Antal mätningar",
            history.Length.ToString());

        AnsiConsole.Write(statistics);
        AnsiConsole.WriteLine();

        var table = new Table()
            .RoundedBorder()
            .BorderColor(Color.Grey);

        table.AddColumn("Tidpunkt");

        table.AddColumn(
            new TableColumn("Temp.").RightAligned());

        table.AddColumn(
            new TableColumn("Fukt").RightAligned());

        bool showSource = AnsiConsole.Profile.Width >= 60;

        if (showSource)
        {
            table.AddColumn("Källa");
        }

        foreach (var point in history)
        {
            var cells = new List<string>
            {
                FormatTimestamp(point.TimeStamp),

                $"[{Accent}]{Number(point.Temperature)} °C[/]",

                $"[{Purple}]{Number(point.Humidity)} %[/]"
            };

            if (showSource)
            {
                cells.Add(Safe(point.DataSource));
            }

            table.AddRow(cells.ToArray());
        }

        AnsiConsole.Write(table);

        Pause();
    }

    private void ImportCsv()
    {
        AnsiConsole.Clear();

        AnsiConsole.Write(
            new Rule($"[{Accent} bold]IMPORTERA CSV[/]")
                .RuleStyle(Muted));

        string path = AnsiConsole.Prompt(
            new TextPrompt<string>("Sökväg till CSV")
                .DefaultValue(DefaultCsvPath()));

        path = path.Trim().Trim('"');

        try
        {
            var file = new FileInfo(path);

            if (!file.Exists || file.Length == 0)
            {
                Pause(
                    file.Exists
                        ? "CSV-filen är tom."
                        : "CSV-filen hittades inte.");

                return;
            }

            using var db = new WeatherDbContextFactory()
                .CreateDbContext([]);

            var importer = new CsvImportService(db);

            importer.Import(file.FullName);
        }
        catch (Exception ex)
        {
            Pause(ex.GetBaseException().Message);
            return;
        }

        Pause();
        Refresh();
    }

    private void FetchLiveWeather()
    {
        AnsiConsole.Clear();

        AnsiConsole.Write(
            new Rule($"[{Accent} bold]LIVE WEATHER - OPEN-METEO[/]")
                .RuleStyle(Muted));

        AnsiConsole.MarkupLine(
            $"[{Muted}]Hämtar aktuell väderdata från Härnösand...[/]");

        AnsiConsole.WriteLine();

        try
        {
            using var db = new WeatherDbContextFactory()
                .CreateDbContext([]);

            var weatherApi = new WeatherApiService(db);

            weatherApi.ImportWeatherFromMeteo();
        }
        catch (Exception ex)
        {
            Pause(ex.GetBaseException().Message);
            return;
        }

        Pause();

        Refresh();
    }

    private static void ShowImportLog()
    {
        AnsiConsole.Clear();

        AnsiConsole.Write(
            new Rule($"[{Accent} bold]IMPORTLOGG[/]")
                .RuleStyle(Muted));

        string path = Path.Combine(
            AppContext.BaseDirectory,
            "bad_data.log");

        try
        {
            string[] lines = File.Exists(path)
                ? File.ReadAllLines(path)
                : [];

            if (lines.Length == 0)
            {
                Pause("Det finns inga avvisade rader i importloggen.");
                return;
            }

            AnsiConsole.MarkupLine(
                $"[{Warning}]Antal förkastade rader: {lines.Length}[/]");

            AnsiConsole.WriteLine();

            AnsiConsole.Write(
                Card(
                    "Avvisade rader",
                    string.Join(
                        "\n",
                        lines.Select(line =>
                            Safe(line.Replace("\t", "  │  ")))),
                    Warning));

            Pause();
        }
        catch (IOException ex)
        {
            Pause(ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            Pause(ex.Message);
        }
    }

    private static string DefaultCsvPath()
    {
        const string fileName = "weather_data.csv";

        string outputPath = Path.Combine(
            AppContext.BaseDirectory,
            fileName);

        if (File.Exists(outputPath))
        {
            return outputPath;
        }

        for (
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            directory is not null;
            directory = directory.Parent)
        {
            if (File.Exists(
                Path.Combine(
                    directory.FullName,
                    "FailSafeWeatherMonitor.Console.csproj")))
            {
                return Path.Combine(
                    directory.FullName,
                    fileName);
            }
        }

        return outputPath;
    }

    private static Panel Card(
        string title,
        string content,
        string color)
    {
        return new Panel(new Markup(content))
            .Header($"[{color}]{Safe(title)}[/]")
            .RoundedBorder()
            .BorderStyle(Style.Parse(color))
            .Padding(1, 0, 1, 0)
            .Expand();
    }

    private static void Pause(string? message = null)
    {
        if (message is not null)
        {
            AnsiConsole.MarkupLine(
                $"[{Warning}]{Safe(message)}[/]");
        }

        AnsiConsole.MarkupLine(
            $"\n[{Muted}]Tryck på valfri tangent för att gå tillbaka.[/]");

        Console.ReadKey(intercept: true);
    }

    private static string Safe(string text)
    {
        return Markup.Escape(
            string.Concat(
                text.Where(character =>
                    !char.IsControl(character))));
    }

    private static string Number(double value)
    {
        return value.ToString("F1", Swedish);
    }

    private static string FormatTimestamp(DateTime time)
    {
        return time.ToString("yyyy-MM-dd HH:mm", Swedish);
    }

    private sealed record DashboardData(
        string[] Stations,
        string? Station,
        int Total,
        WeatherDataPoint[] History);

    private sealed record StationChoice(string? Name);
}