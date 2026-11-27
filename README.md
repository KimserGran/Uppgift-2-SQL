# FailSafeWeatherMonitor


## Contributors:

- Fredrik Göksu
- Kim Granzell
- Robin Wedberg

# Project Description

FailSafe WeatherMonitor is a C# console application designed to collect, validate, store, and analyze meteorological data. The application was developed as part of a DevSecOps Engineer education, with a focus on database integration, data validation, fault tolerance, and error handling.

The application integrates historical weather measurements from a local CSV file with current weather data from the Open-Meteo API. All valid measurements are stored in a SQL Server database using Entity Framework Core.

An interactive console interface powered by Spectre.Console allows users to import data, retrieve current weather measurements, and explore historical weather statistics.

## Features

- Historical weather data import from CSV files.
- Live weather data retrieval from the Open-Meteo API for Härnösand, Sweden.
- Defensive data validation and measurement range checks.
- Automatic rejection and logging of corrupted data in bad_data.log.
- Duplicate prevention based on station name and timestamp.
- Persistent data storage using SQL Server LocalDB.
- Database schema management through EF Core Migrations.
- Weather station selection and historical measurement filtering.
- Minimum, maximum, and average temperature calculations using LINQ.
- Interactive console interface powered by Spectre.Console.
- Exception handling for file operations, network requests, and database operations.
- External database configuration through appsettings.json.

