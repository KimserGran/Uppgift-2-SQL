namespace FailSafeWeatherMonitor.Core.Models;

public class WeatherDataPoint
{
    public int Id { get; set; }
    public string StationName { get; set; } = string.Empty;
    public DateTime TimeStamp { get; set; }
    public double Temperature { get; set; }
    public double Humidity { get; set; }
    public string DataSource { get; set; } = string.Empty;

}