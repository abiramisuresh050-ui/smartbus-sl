using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartBus.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTripTrackingFieldsToSchedule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ActualEndTimeUtc",
                table: "Schedules",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ActualStartTimeUtc",
                table: "Schedules",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CurrentStopSequence",
                table: "Schedules",
                type: "int",
                nullable: false,
                defaultValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ActualEndTimeUtc",
                table: "Schedules");

            migrationBuilder.DropColumn(
                name: "ActualStartTimeUtc",
                table: "Schedules");

            migrationBuilder.DropColumn(
                name: "CurrentStopSequence",
                table: "Schedules");
        }
    }
}
