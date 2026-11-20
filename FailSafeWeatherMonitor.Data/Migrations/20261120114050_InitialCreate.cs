using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FailSafeWeatherMonitor.Data.Migrations;

/// <inheritdoc />
public partial class _20261120114050_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "WeatherDataPoints",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                StationName = table.Column<string>(type: "nvarchar(450)", nullable: false),
                TimeStamp = table.Column<DateTime>(type: "datetime2", nullable: false),
                Temperature = table.Column<double>(type: "float", nullable: false),
                Humidity = table.Column<double>(type: "float", nullable: false),
                DataSource = table.Column<string>(type: "nvarchar(max)", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_WeatherDataPoints", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_WeatherDataPoints_StationName_TimeStamp",
            table: "WeatherDataPoints",
            columns: new[] { "StationName", "TimeStamp" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "WeatherDataPoints");
    }
}
