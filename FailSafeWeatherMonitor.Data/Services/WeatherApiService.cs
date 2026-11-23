using System.Globalization;
using System.Text.Json;
using FailSafeWeatherMonitor.Core.Models;

namespace FailSafeWeatherMonitor.Data.Services;

public class WeatherApiService
{
    private readonly WeatherDbContext _db;

    public WeatherApiService(WeatherDbContext db)
    {
        _db = db;
    }

    public void ImportWeatherFromMeteo()
    {
        string url = "https://api.open-meteo.com/v1/forecast" +
                "?latitude=62.6323&longitude=17.9379" +
                "&current=temperature_2m,relative_humidity_2m" +
                "&timezone=Europe%2FStockholm";

        try
        {
            using var httpClient = new HttpClient();
            httpClient.Timeout = TimeSpan.FromSeconds(15);

            using var httpResponse = httpClient.GetAsync(url).GetAwaiter().GetResult();

            httpResponse.EnsureSuccessStatusCode();

            string json = httpResponse.Content
                .ReadAsStringAsync()
                .GetAwaiter()
                .GetResult();

            using JsonDocument document = JsonDocument.Parse(json);

            JsonElement current = document.RootElement.GetProperty("current");

            string time = current.GetProperty("time").GetString()
                ?? throw new FormatException("Missing timestamp.");

            if (!DateTime.TryParseExact(
                time,
                "yyyy-MM-dd'T'HH:mm",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime timestamp))
            {
                throw new FormatException("Invalid timestamp.");
            }

            double temperature = current.GetProperty("temperature_2m").GetDouble();
            double humidity = current.GetProperty("relative_humidity_2m").GetDouble();

            if (!double.IsFinite(temperature) ||
                !double.IsFinite(humidity) ||
                temperature < -60 ||
                temperature > 60 ||
                humidity < 0 ||
                humidity > 100)
            {
                throw new FormatException("Invalid weather measurements.");
            }

            string stationName = "Harnosand_API";

            bool exists = _db.WeatherDataPoints.Any(w =>
                w.StationName == stationName &&
                w.TimeStamp == timestamp);

            if (exists)
            {
                Console.WriteLine("Measurement already exists in database.");
                return;
            }

            var weatherData = new WeatherDataPoint
            {
                StationName = stationName,
                TimeStamp = timestamp,
                Temperature = temperature,
                Humidity = humidity,
                DataSource = "API"
            };

            _db.WeatherDataPoints.Add(weatherData);
            _db.SaveChanges();

            Console.WriteLine("Weather data saved successfully!");
            Console.WriteLine($"Station: {stationName}");
            Console.WriteLine($"Timestamp: {timestamp:yyyy-MM-dd HH:mm}");
            Console.WriteLine($"Temperature: {temperature:F1} °C");
            Console.WriteLine($"Humidity: {humidity:F1} %");
        }
        catch (HttpRequestException ex)
        {
            Console.WriteLine($"API request failed: {ex.Message}");
        }
        catch (TaskCanceledException)
        {
            Console.WriteLine("API request timed out.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Weather import failed: {ex.Message}");
        }
    }
}
