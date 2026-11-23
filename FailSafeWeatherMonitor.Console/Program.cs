using FailSafeWeatherMonitor.Data;
using FailSafeWeatherMonitor.Data.Services;

using var db = new WeatherDbContextFactory().CreateDbContext([]);

var importer = new CsvImportService(db);

string filePath = Path.Combine(
    AppContext.BaseDirectory,
    "weather_data.csv");

importer.Import(filePath);

Console.WriteLine("Press any key to exit...");
Console.ReadKey();