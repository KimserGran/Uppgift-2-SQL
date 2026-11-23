using System.Globalization;
using FailSafeWeatherMonitor.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace FailSafeWeatherMonitor.Data.Services;

public class CsvImportService
{
    private readonly WeatherDbContext _db;

    public CsvImportService(WeatherDbContext db)
    {
        _db = db;
    }

    public void Import(string filePath)
    {
        int imported = 0;
        int rejected = 0;
        int duplicates = 0;

        string logPath = Path.Combine(
            AppContext.BaseDirectory, "bad_data.log");

        try
        {
            string[] lines = File.ReadAllLines(filePath);

            File.WriteAllText(logPath, string.Empty);

            foreach (string line in lines.Skip(1))
            {
                string[] fields = line.Split('\t');

                if (fields.Length != 4)
                {
                    RejectLine(line);
                    continue;
                }

                string stationName = fields[0].Trim();

                if (string.IsNullOrWhiteSpace(stationName))
                {
                    RejectLine(line);
                    continue;
                }

                bool validDate = DateTime.TryParseExact(
                    fields[1],
                    "yyyy-MM-dd HH:mm:ss",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTime timestamp);

                bool validTemperature = double.TryParse(
                    fields[2],
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out double temperature);

                bool validHumidity = double.TryParse(
                    fields[3],
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out double humidity);

                if (!validDate ||
                    !validTemperature ||
                    !validHumidity ||
                    temperature < -60 ||
                    temperature > 60 ||
                    humidity < 0 ||
                    humidity > 100)
                {
                    RejectLine(line);
                    continue;
                }

                bool exists = _db.WeatherDataPoints.Any(w =>
                    w.StationName == stationName &&
                    w.TimeStamp == timestamp);

                if (exists)
                {
                    duplicates++;
                    continue;
                }

                var weatherData = new WeatherDataPoint
                {
                    StationName = stationName,
                    TimeStamp = timestamp,
                    Temperature = temperature,
                    Humidity = humidity,
                    DataSource = "CSV-File"
                };

                _db.WeatherDataPoints.Add(weatherData);
                _db.SaveChanges();

                imported++;
            }

            Console.WriteLine($"Imported: {imported}");
            Console.WriteLine($"Rejected: {rejected}");
            Console.WriteLine($"Duplicates: {duplicates}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Import failed: {ex.Message}");
        }

        void RejectLine(string line)
        {
            File.AppendAllText(logPath, line + Environment.NewLine);
            rejected++;
        }
    }
}